using System.Collections.Concurrent;
using LoginApp.Api.Models;
using Microsoft.Extensions.Options;

namespace LoginApp.Api.Services;

public class LoginAttemptService : ILoginAttemptService
{
    private sealed class AttemptState
    {
        public int FailedCount { get; set; }
        public DateTime? LockedUntilUtc { get; set; }
    }

    private readonly ConcurrentDictionary<string, AttemptState> _attempts = new(StringComparer.OrdinalIgnoreCase);
    private readonly SessionSettings _settings;

    public LoginAttemptService(IOptions<SessionSettings> options)
    {
        _settings = options.Value;
    }

    public bool EstaBloqueado(string clave, out TimeSpan tiempoRestante)
    {
        tiempoRestante = TimeSpan.Zero;
        if (!_attempts.TryGetValue(clave, out var state)) return false;

        if (state.LockedUntilUtc.HasValue)
        {
            var diff = state.LockedUntilUtc.Value - DateTime.UtcNow;
            if (diff > TimeSpan.Zero)
            {
                tiempoRestante = diff;
                return true;
            }

            // Bloqueo expirado: reiniciar contador
            _attempts.TryRemove(clave, out _);
        }

        return false;
    }

    public int RegistrarFallo(string clave)
    {
        var state = _attempts.AddOrUpdate(
            clave,
            _ => new AttemptState { FailedCount = 1 },
            (_, existing) =>
            {
                existing.FailedCount++;
                if (existing.FailedCount >= _settings.MaxFailedAttempts)
                {
                    existing.LockedUntilUtc = DateTime.UtcNow.AddMinutes(_settings.LockoutMinutes);
                }
                return existing;
            });

        return Math.Max(0, _settings.MaxFailedAttempts - state.FailedCount);
    }

    public void Reiniciar(string clave)
    {
        _attempts.TryRemove(clave, out _);
    }

    public int IntentosRestantes(string clave)
    {
        if (!_attempts.TryGetValue(clave, out var state))
            return _settings.MaxFailedAttempts;

        return Math.Max(0, _settings.MaxFailedAttempts - state.FailedCount);
    }
}
