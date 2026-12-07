using System.Text.Json;
using LoginApp.Api.DTOs;

namespace LoginApp.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado en la solicitud {Method} {Path}",
                context.Request.Method, context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var error = new ApiErrorDto
            {
                Code = "INTERNAL_SERVER_ERROR",
                Message = "Ocurrió un error interno al procesar la solicitud."
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(error));
        }
    }
}
