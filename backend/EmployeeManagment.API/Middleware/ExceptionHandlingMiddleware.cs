using System.Net;
using System.Text.Json;
using EmployeeManagment.Application.Common.Exceptions;

namespace EmployeeManagment.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
            await WriteErrorAsync(context, ex);
        }
    }

    private async Task WriteErrorAsync(HttpContext context, Exception ex)
    {
        var (status, message) = ex switch
        {
            ValidationException ve => (HttpStatusCode.BadRequest, ve.Message),
            UnauthorizedAccessException ua => (HttpStatusCode.Forbidden, ua.Message),
            KeyNotFoundException knf => (HttpStatusCode.NotFound, knf.Message),
            _ => (HttpStatusCode.InternalServerError, "حدث خطأ غير متوقع.")
        };

        if (status == HttpStatusCode.InternalServerError)
            _logger.LogError(ex, "Unhandled exception");
        else
            _logger.LogWarning(ex, "Handled exception: {Message}", message);

        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = (int)status;
        var payload = JsonSerializer.Serialize(new { message });
        await context.Response.WriteAsync(payload);
    }
}
