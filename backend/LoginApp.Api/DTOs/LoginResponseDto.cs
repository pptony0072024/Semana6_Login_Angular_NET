namespace LoginApp.Api.DTOs;

public class LoginResponseDto
{
    public bool Autenticado { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public UsuarioDto? Usuario { get; set; }
    public DateTime ExpiraEnUtc { get; set; }
}

public class UsuarioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
