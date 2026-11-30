using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Middleware;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            RequestEntityTooLargeException =>
                (StatusCodes.Status413PayloadTooLarge, "Payload Too Large", "The uploaded file exceeds the configured size limit."),
            EmailDeliveryUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable, "Service Unavailable", "Password reset delivery is temporarily unavailable."),
            FileNotFoundException or KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Not Found", "The requested resource was not found."),
            UnauthorizedAccessException =>
                (StatusCodes.Status403Forbidden, "Forbidden", "You do not have permission to perform this operation."),
            ArgumentException =>
                (StatusCodes.Status400BadRequest, "Bad Request", "The request contains invalid values."),
            InvalidOperationException invalidOperation =>
                (StatusCodes.Status409Conflict, "Conflict",
                    string.IsNullOrWhiteSpace(invalidOperation.Message)
                        ? "The operation conflicts with the current resource state."
                        : invalidOperation.Message),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "Conflict", "A resource with the same unique value already exists."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            logger.LogError(exception, "Unhandled PharmaFlow API error.");
            return false;
        }

        logger.LogWarning(exception, "Handled PharmaFlow API error {StatusCode}: {Title}", statusCode, title);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }
}
