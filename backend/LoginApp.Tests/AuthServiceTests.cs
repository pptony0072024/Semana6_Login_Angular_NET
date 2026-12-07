using LoginApp.Api.DTOs;
using LoginApp.Api.Models;
using LoginApp.Api.Repositories;
using LoginApp.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Xunit;

namespace LoginApp.Tests;

public class AuthServiceTests
{
    private static AuthService CrearServicio()
    {
        var settings = Options.Create(new SessionSettings
        {
            MaxFailedAttempts = 3,
            LockoutMinutes = 1
        });
        var hasher = new PasswordHasher<Usuario>();
        var repo = new UsuarioRepositoryInMemory(hasher);
        var attempts = new LoginAttemptService(settings);
        return new AuthService(repo, hasher, attempts);
    }

    [Fact]
    public void ValidarCredenciales_ConCredencialesValidas_RetornaExito()
    {
        var service = CrearServicio();
        var resultado = service.ValidarCredenciales(new LoginRequestDto
        {
            Correo = "admin@uniandes.edu.ec",
            Clave = "Admin123!"
        });

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Usuario);
        Assert.Equal("José Antonio Correa", resultado.Usuario!.Nombre);
        Assert.Equal("admin", resultado.Usuario.Rol);
    }

    [Fact]
    public void ValidarCredenciales_ConClaveIncorrecta_RetornaFalloEIntentosRestantes()
    {
        var service = CrearServicio();
        var resultado = service.ValidarCredenciales(new LoginRequestDto
        {
            Correo = "admin@uniandes.edu.ec",
            Clave = "Incorrecta"
        });

        Assert.False(resultado.Exitoso);
        Assert.Equal("INVALID_CREDENTIALS", resultado.ErrorCode);
        Assert.Equal(2, resultado.IntentosRestantes);
    }

    [Fact]
    public void ValidarCredenciales_TrasSuperarIntentos_BloqueaUsuario()
    {
        var service = CrearServicio();
        var requestInvalido = new LoginRequestDto
        {
            Correo = "estudiante@uniandes.edu.ec",
            Clave = "MalaClave"
        };

        service.ValidarCredenciales(requestInvalido);
        service.ValidarCredenciales(requestInvalido);
        service.ValidarCredenciales(requestInvalido);

        var cuartoIntento = service.ValidarCredenciales(new LoginRequestDto
        {
            Correo = "estudiante@uniandes.edu.ec",
            Clave = "Clave123!"
        });

        Assert.False(cuartoIntento.Exitoso);
        Assert.True(cuartoIntento.Bloqueado);
        Assert.Equal("TOO_MANY_ATTEMPTS", cuartoIntento.ErrorCode);
    }
}
