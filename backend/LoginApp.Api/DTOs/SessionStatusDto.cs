namespace LoginApp.Api.DTOs;

public class SessionStatusDto
{
    public bool Autenticado { get; set; }
    public UsuarioDto? Usuario { get; set; }
    public string? CookieNombre { get; set; }
    public DateTime? IniciadaEnUtc { get; set; }
    public DateTime? ExpiraEnUtc { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}
