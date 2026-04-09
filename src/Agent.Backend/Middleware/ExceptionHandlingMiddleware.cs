using System.Net;
using System.Text.Json;
using Agent.Backend.DTOs;

namespace Agent.Backend.Middleware;

/// <summary>
/// Global exception handling middleware.
/// Catches all unhandled exceptions and returns consistent error responses.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var errorResponse = new ErrorResponse
        {
            Error = new ErrorDetail
            {
                Code = GetErrorCode(exception),
                Message = GetErrorMessage(exception),
                Timestamp = DateTime.UtcNow,
                Path = context.Request.Path,
                RequestId = context.TraceIdentifier
            }
        };

        // Include stack trace in development only
        if (_env.IsDevelopment())
        {
            errorResponse.Error.ValidationErrors = new Dictionary<string, string[]>
            {
                ["Exception"] = new[] { exception.ToString() }
            };
        }

        context.Response.StatusCode = GetStatusCode(exception);

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, options));
    }

    private static int GetStatusCode(Exception exception)
    {
        return exception switch
        {
            ArgumentException or ArgumentNullException or InvalidOperationException => (int)HttpStatusCode.BadRequest,
            UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
            KeyNotFoundException => (int)HttpStatusCode.NotFound,
            NotImplementedException => (int)HttpStatusCode.NotImplemented,
            _ => (int)HttpStatusCode.InternalServerError
        };
    }

    private static string GetErrorCode(Exception exception)
    {
        return exception switch
        {
            ArgumentException or ArgumentNullException or InvalidOperationException => ErrorCodes.ValidationError,
            UnauthorizedAccessException => ErrorCodes.Unauthorized,
            KeyNotFoundException => ErrorCodes.ProposalNotFound,
            NotImplementedException => "NOT_IMPLEMENTED",
            _ => "INTERNAL_SERVER_ERROR"
        };
    }

    private string GetErrorMessage(Exception exception)
    {
        // Don't expose internal error details in production
        if (_env.IsProduction())
        {
            return exception switch
            {
                ArgumentException or ArgumentNullException => "Invalid request parameters",
                InvalidOperationException => "Invalid operation",
                UnauthorizedAccessException => "Access denied",
                KeyNotFoundException => "Resource not found",
                _ => "An error occurred while processing your request"
            };
        }

        return exception.Message;
    }
}

/// <summary>
/// Extension methods for middleware registration.
/// </summary>
public static class ExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseExceptionHandlingMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}
