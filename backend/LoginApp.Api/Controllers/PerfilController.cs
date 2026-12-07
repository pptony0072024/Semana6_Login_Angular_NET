using LoginApp.Api.DTOs;
using LoginApp.Api.Filters;
using LoginApp.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LoginApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[RequireSession]
public class PerfilController : ControllerBase
{
    /// <summary>
    /// Recurso protegido accesible para cualquier usuario con sesión válida en el backend.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status401Unauthorized)]
    public IActionResult ObtenerPerfil()
    {
        var registro = (SessionRecord)HttpContext.Items["SessionRecord"]!;
        Request.Cookies.TryGetValue("usuario_nombre", out var cookieNombre);

        return Ok(new
        {
            mensaje = "Acceso autorizado al perfil protegido.",
            usuario = new UsuarioDto
            {
                Id = registro.UsuarioId,
                Nombre = registro.Nombre,
                Correo = registro.Correo,
                Rol = registro.Rol
            },
            cookieNombre,
            sesionIniciadaUtc = registro.IniciadaEnUtc,
            sesionExpiraUtc = registro.ExpiraEnUtc
        });
    }

    /// <summary>
    /// Recurso protegido restringido al rol 'admin' (devuelve 403 Forbidden a otros roles).
    /// </summary>
    [HttpGet("admin")]
    [RequireRole("admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    public IActionResult ObtenerPanelAdmin()
    {
        var registro = (SessionRecord)HttpContext.Items["SessionRecord"]!;
        return Ok(new
        {
            mensaje = $"Bienvenido al panel de administración, {registro.Nombre}.",
            rolVerificado = registro.Rol,
            fechaServidorUtc = DateTime.UtcNow
        });
    }
}
