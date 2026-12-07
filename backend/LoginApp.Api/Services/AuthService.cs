using LoginApp.Api.DTOs;
using LoginApp.Api.Models;
using LoginApp.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace LoginApp.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    private readonly ILoginAttemptService _attemptService;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        IPasswordHasher<Usuario> passwordHasher,
        ILoginAttemptService attemptService)
    {
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _attemptService = attemptService;
    }

    public AuthResult ValidarCredenciales(LoginRequestDto request)
    {
        var correoNormalizado = request.Correo.Trim().ToLowerInvariant();

        if (_attemptService.EstaBloqueado(correoNormalizado, out var tiempoRestante))
        {
            var segundos = Math.Max(1, (int)Math.Ceiling(tiempoRestante.TotalSeconds));
            return new AuthResult(
                Exitoso: false,
                Usuario: null,
                ErrorCode: "TOO_MANY_ATTEMPTS",
                Mensaje: $"Demasiados intentos fallidos. Intenta nuevamente en {segundos} segundos.",
                IntentosRestantes: 0,
                Bloqueado: true);
        }

        var usuario = _usuarioRepository.ObtenerPorCorreo(correoNormalizado);
        if (usuario is null)
        {
            var restantes = _attemptService.RegistrarFallo(correoNormalizado);
            return new AuthResult(
                Exitoso: false,
                Usuario: null,
                ErrorCode: "INVALID_CREDENTIALS",
                Mensaje: "Correo o contraseña incorrectos.",
                IntentosRestantes: restantes);
        }

        var verificacion = _passwordHasher.VerifyHashedPassword(usuario, usuario.ClaveHash, request.Clave);
        if (verificacion == PasswordVerificationResult.Failed)
        {
            var restantes = _attemptService.RegistrarFallo(correoNormalizado);
            return new AuthResult(
                Exitoso: false,
                Usuario: null,
                ErrorCode: "INVALID_CREDENTIALS",
                Mensaje: "Correo o contraseña incorrectos.",
                IntentosRestantes: restantes);
        }

        _attemptService.Reiniciar(correoNormalizado);
        return new AuthResult(Exitoso: true, Usuario: usuario, ErrorCode: null, Mensaje: "Autenticación exitosa.");
    }
}
