using LoginApp.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace LoginApp.Api.Repositories;

public class UsuarioRepositoryInMemory : IUsuarioRepository
{
    private readonly List<Usuario> _usuarios;

    public UsuarioRepositoryInMemory(IPasswordHasher<Usuario> passwordHasher)
    {
        var admin = new Usuario
        {
            Id = 1,
            Correo = "admin@uniandes.edu.ec",
            Nombre = "José Antonio Correa",
            Rol = "admin",
            Activo = true
        };
        admin.ClaveHash = passwordHasher.HashPassword(admin, "Admin123!");

        var estudiante = new Usuario
        {
            Id = 2,
            Correo = "estudiante@uniandes.edu.ec",
            Nombre = "Ana Pérez",
            Rol = "estudiante",
            Activo = true
        };
        estudiante.ClaveHash = passwordHasher.HashPassword(estudiante, "Clave123!");

        _usuarios = new List<Usuario> { admin, estudiante };
    }

    public Usuario? ObtenerPorCorreo(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo)) return null;
        return _usuarios.FirstOrDefault(u =>
            u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase) && u.Activo);
    }

    public Usuario? ObtenerPorId(int id)
    {
        return _usuarios.FirstOrDefault(u => u.Id == id && u.Activo);
    }
}
