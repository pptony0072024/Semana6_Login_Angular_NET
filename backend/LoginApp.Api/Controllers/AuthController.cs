using LoginApp.Api.DTOs;
using LoginApp.Api.Filters;
using LoginApp.Api.Models;
using LoginApp.Api.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LoginApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string UsuarioNombreCookie = "usuario_nombre";
    private const string XsrfCookieName = "XSRF-TOKEN";
    private const string SessionCookieName = ".LoginApp.Session";

    private readonly IAuthService _authService;
    private readonly ISessionRegistry _sessionRegistry;
    private readonly IAntiforgery _antiforgery;
    private readonly SessionSettings _settings;

    public AuthController(
        IAuthService authService,
        ISessionRegistry sessionRegistry,
        IAntiforgery antiforgery,
        IOptions<SessionSettings> settings)
    {
        _authService = authService;
        _sessionRegistry = sessionRegistry;
        _antiforgery = antiforgery;
        _settings = settings.Value;
    }

    /// <summary>
    /// Emite un token CSRF/XSRF para proteger solicitudes POST posteriores.
    /// </summary>
    [HttpGet("csrf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ObtenerCsrfToken()
    {
        var token = EmitirCookieXsrf();
        return Ok(new { token });
    }

    /// <summary>
    /// Inicia sesión validando credenciales, regenerando la sesión del servidor y emitiendo cookies seguras.
    /// </summary>
    [HttpPost("login")]
    [ValidateXsrf]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status429TooManyRequests)]
    public IActionResult Login([FromBody] LoginRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            var errores = ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            return BadRequest(new ApiErrorDto
            {
                Code = "VALIDATION_ERROR",
                Message = "Los datos enviados no son válidos.",
                Errors = errores
            });
        }

        var resultado = _authService.ValidarCredenciales(request);
        if (!resultado.Exitoso || resultado.Usuario is null)
        {
            var errorDto = new ApiErrorDto
            {
                Code = resultado.ErrorCode ?? "INVALID_CREDENTIALS",
                Message = resultado.Mensaje ?? "Credenciales inválidas.",
                RemainingAttempts = resultado.IntentosRestantes
            };

            if (resultado.Bloqueado)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, errorDto);
            }

            return Unauthorized(errorDto);
        }

        // Regeneración de sesión para mitigar ataques de fijación de sesión
        var tokenAnterior = HttpContext.Session.GetString(RequireSessionAttribute.SessionTokenKey);
        _sessionRegistry.Revocar(tokenAnterior);
        HttpContext.Session.Clear();

        var duracion = TimeSpan.FromMinutes(_settings.IdleTimeoutMinutes);
        var nuevoTokenSesion = _sessionRegistry.CrearSesion(
            resultado.Usuario.Id,
            resultado.Usuario.Nombre,
            resultado.Usuario.Correo,
            resultado.Usuario.Rol,
            duracion);

        HttpContext.Session.SetString(RequireSessionAttribute.SessionTokenKey, nuevoTokenSesion);
        HttpContext.Session.SetInt32(RequireSessionAttribute.UsuarioIdKey, resultado.Usuario.Id);
        HttpContext.Session.SetString(RequireSessionAttribute.UsuarioNombreKey, resultado.Usuario.Nombre);
        HttpContext.Session.SetString(RequireSessionAttribute.UsuarioCorreoKey, resultado.Usuario.Correo);
        HttpContext.Session.SetString(RequireSessionAttribute.UsuarioRolKey, resultado.Usuario.Rol);

        // Cookie auxiliar con el nombre del usuario (sin datos sensibles)
        Response.Cookies.Append(UsuarioNombreCookie, resultado.Usuario.Nombre, new CookieOptions
        {
            HttpOnly = false,
            Secure = DebeUsarSecure(),
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.Add(duracion),
            IsEssential = true
        });

        // Rotar token XSRF tras autenticación
        EmitirCookieXsrf();

        return Ok(new LoginResponseDto
        {
            Autenticado = true,
            Mensaje = "Inicio de sesión exitoso.",
            ExpiraEnUtc = DateTime.UtcNow.Add(duracion),
            Usuario = new UsuarioDto
            {
                Id = resultado.Usuario.Id,
                Nombre = resultado.Usuario.Nombre,
                Correo = resultado.Usuario.Correo,
                Rol = resultado.Usuario.Rol
            }
        });
    }

    /// <summary>
    /// Valida la sesión activa directamente en el backend (.NET Session + SessionRegistry).
    /// </summary>
    [HttpGet("session")]
    [ProducesResponseType(typeof(SessionStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status401Unauthorized)]
    public IActionResult ValidarSesion()
    {
        var tokenSesion = HttpContext.Session.GetString(RequireSessionAttribute.SessionTokenKey);
        var duracion = TimeSpan.FromMinutes(_settings.IdleTimeoutMinutes);

        if (string.IsNullOrWhiteSpace(tokenSesion) ||
            !_sessionRegistry.ValidarYRenovar(tokenSesion, duracion, out var registro) ||
            registro is null)
        {
            HttpContext.Session.Clear();
            return Unauthorized(new ApiErrorDto
            {
                Code = "SESSION_EXPIRED",
                Message = "Sesión no válida o expirada en el servidor."
            });
        }

        Request.Cookies.TryGetValue(UsuarioNombreCookie, out var cookieNombre);

        return Ok(new SessionStatusDto
        {
            Autenticado = true,
            CookieNombre = cookieNombre,
            IniciadaEnUtc = registro.IniciadaEnUtc,
            ExpiraEnUtc = registro.ExpiraEnUtc,
            Mensaje = "Sesión válida confirmada por el backend.",
            Usuario = new UsuarioDto
            {
                Id = registro.UsuarioId,
                Nombre = registro.Nombre,
                Correo = registro.Correo,
                Rol = registro.Rol
            }
        });
    }

    /// <summary>
    /// Cierra sesión revocando el token en servidor y limpiando sesión y cookies.
    /// </summary>
    [HttpPost("logout")]
    [ValidateXsrf]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Logout()
    {
        var tokenSesion = HttpContext.Session.GetString(RequireSessionAttribute.SessionTokenKey);
        _sessionRegistry.Revocar(tokenSesion);
        HttpContext.Session.Clear();

        var deleteOptions = new CookieOptions
        {
            Path = "/",
            Secure = DebeUsarSecure(),
            SameSite = SameSiteMode.Lax
        };

        Response.Cookies.Delete(SessionCookieName, deleteOptions);
        Response.Cookies.Delete(UsuarioNombreCookie, deleteOptions);
        EmitirCookieXsrf();

        return Ok(new { mensaje = "Sesión cerrada correctamente." });
    }

    /// <summary>
    /// Endpoint didáctico para simular expiración en servidor sin tocar el localStorage del navegador.
    /// Demuestra que el backend controla la validez real de la sesión.
    /// </summary>
    [HttpPost("expirar-demo")]
    [ValidateXsrf]
    [RequireSession]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult SimularExpiracionEnServidor()
    {
        var tokenSesion = HttpContext.Session.GetString(RequireSessionAttribute.SessionTokenKey);
        _sessionRegistry.Revocar(tokenSesion);
        HttpContext.Session.Clear();

        return Ok(new
        {
            mensaje = "Sesión revocada en el servidor. La próxima consulta protegida devolverá 401."
        });
    }

    private string EmitirCookieXsrf()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        var requestToken = tokens.RequestToken ?? string.Empty;

        Response.Cookies.Append(XsrfCookieName, requestToken, new CookieOptions
        {
            HttpOnly = false, // Debe ser legible por Angular para enviarlo en el header X-XSRF-TOKEN
            Secure = DebeUsarSecure(),
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true
        });

        return requestToken;
    }

    private bool DebeUsarSecure()
    {
        return _settings.CookieSecurePolicy.Equals("Always", StringComparison.OrdinalIgnoreCase)
            || Request.IsHttps;
    }
}
