using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace LoginApp.Api.Services;

public class SessionRegistryInMemory : ISessionRegistry
{
    private readonly ConcurrentDictionary<string, SessionRecord> _sesiones = new();

    public string CrearSesion(int usuarioId, string nombre, string correo, string rol, TimeSpan duracion)
    {
        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToHexString(tokenBytes);
        var ahora = DateTime.UtcNow;
        var registro = new SessionRecord(usuarioId, nombre, correo, rol, ahora, ahora.Add(duracion));
        _sesiones[token] = registro;
        return token;
    }

    public bool ValidarYRenovar(string token, TimeSpan duracion, out SessionRecord? registro)
    {
        registro = null;
        if (string.IsNullOrWhiteSpace(token)) return false;

        if (!_sesiones.TryGetValue(token, out var actual))
            return false;

        if (DateTime.UtcNow > actual.ExpiraEnUtc)
        {
            _sesiones.TryRemove(token, out _);
            return false;
        }

        // Renovación deslizante (sliding expiration)
        var renovado = actual with { ExpiraEnUtc = DateTime.UtcNow.Add(duracion) };
        _sesiones[token] = renovado;
        registro = renovado;
        return true;
    }

    public void Revocar(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            _sesiones.TryRemove(token, out _);
        }
    }
}
