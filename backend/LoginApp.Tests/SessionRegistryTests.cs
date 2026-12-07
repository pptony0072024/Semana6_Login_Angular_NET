using LoginApp.Api.Services;
using Xunit;

namespace LoginApp.Tests;

public class SessionRegistryTests
{
    [Fact]
    public void CrearYValidarSesion_FuncionaCorrectamente()
    {
        var registry = new SessionRegistryInMemory();
        var token = registry.CrearSesion(1, "Ana Pérez", "estudiante@uniandes.edu.ec", "estudiante", TimeSpan.FromMinutes(10));

        var valida = registry.ValidarYRenovar(token, TimeSpan.FromMinutes(10), out var registro);

        Assert.True(valida);
        Assert.NotNull(registro);
        Assert.Equal("Ana Pérez", registro!.Nombre);
    }

    [Fact]
    public void RevocarSesion_InvalidaTokenInmediatamente()
    {
        var registry = new SessionRegistryInMemory();
        var token = registry.CrearSesion(1, "Ana Pérez", "estudiante@uniandes.edu.ec", "estudiante", TimeSpan.FromMinutes(10));

        registry.Revocar(token);
        var valida = registry.ValidarYRenovar(token, TimeSpan.FromMinutes(10), out var registro);

        Assert.False(valida);
        Assert.Null(registro);
    }
}
