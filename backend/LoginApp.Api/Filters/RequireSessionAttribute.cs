using LoginApp.Api.DTOs;
using LoginApp.Api.Models;
using LoginApp.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace LoginApp.Api.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireSessionAttribute : Attribute, IActionFilter
{
    public const string SessionTokenKey = "SessionToken";
    public const string UsuarioIdKey = "UsuarioId";
    public const string UsuarioNombreKey = "UsuarioNombre";
    public const string UsuarioCorreoKey = "UsuarioCorreo";
    public const string UsuarioRolKey = "UsuarioRol";

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var httpContext = context.HttpContext;
        var sessionToken = httpContext.Session.GetString(SessionTokenKey);
        var registry = httpContext.RequestServices.GetRequiredService<ISessionRegistry>();
        var settings = httpContext.RequestServices.GetRequiredService<IOptions<SessionSettings>>().Value;

        if (string.IsNullOrWhiteSpace(sessionToken) ||
            !registry.ValidarYRenovar(sessionToken, TimeSpan.FromMinutes(settings.IdleTimeoutMinutes), out var registro) ||
            registro is null)
        {
            httpContext.Session.Clear();
            context.Result = new UnauthorizedObjectResult(new ApiErrorDto
            {
                Code = "SESSION_EXPIRED",
                Message = "No existe una sesión activa o tu sesión ha expirado. Inicia sesión nuevamente."
            });
            return;
        }

        httpContext.Items["SessionRecord"] = registro;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
