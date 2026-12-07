namespace LoginApp.Api.Services;

public interface ILoginAttemptService
{
    bool EstaBloqueado(string clave, out TimeSpan tiempoRestante);
    int RegistrarFallo(string clave);
    void Reiniciar(string clave);
    int IntentosRestantes(string clave);
}
