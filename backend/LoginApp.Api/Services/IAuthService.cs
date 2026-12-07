using LoginApp.Api.DTOs;
using LoginApp.Api.Models;

namespace LoginApp.Api.Services;

public record AuthResult(bool Exitoso, Usuario? Usuario, string? ErrorCode, string? Mensaje, int? IntentosRestantes = null, bool Bloqueado = false);

public interface IAuthService
{
    AuthResult ValidarCredenciales(LoginRequestDto request);
}
