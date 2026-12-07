using LoginApp.Api.DTOs;
using LoginApp.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LoginApp.Api.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireRoleAttribute : Attribute, IActionFilter
{
    private readonly string _rolRequerido;

    public RequireRoleAttribute(string rolRequerido)
    {
        _rolRequerido = rolRequerido;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.HttpContext.Items["SessionRecord"] is not SessionRecord registro)
        {
            context.Result = new UnauthorizedObjectResult(new ApiErrorDto
            {
                Code = "UNAUTHORIZED",
                Message = "Debes iniciar sesión para acceder a este recurso."
            });
            return;
        }

        if (!registro.Rol.Equals(_rolRequerido, StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new ObjectResult(new ApiErrorDto
            {
                Code = "FORBIDDEN",
                Message = $"Acceso denegado. Se requiere el rol '{_rolRequerido}' para acceder a este recurso."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
