using LoginApp.Api.Models;

namespace LoginApp.Api.Repositories;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorCorreo(string correo);
    Usuario? ObtenerPorId(int id);
}
