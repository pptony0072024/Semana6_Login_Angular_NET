namespace LoginApp.Api.Services;

public record SessionRecord(int UsuarioId, string Nombre, string Correo, string Rol, DateTime IniciadaEnUtc, DateTime ExpiraEnUtc);

public interface ISessionRegistry
{
    string CrearSesion(int usuarioId, string nombre, string correo, string rol, TimeSpan duracion);
    bool ValidarYRenovar(string token, TimeSpan duracion, out SessionRecord? registro);
    void Revocar(string? token);
}
