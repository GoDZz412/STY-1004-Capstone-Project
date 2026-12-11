using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IoTPlatform.Api.Errors;

/// <summary>
/// Turns any exception that escapes a controller into a ProblemDetails response (CONTRACT.md §4).
/// Controllers never catch exceptions themselves: they let them reach this handler.
/// </summary>
public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = Map(exception);

        if (status == StatusCodes.Status500InternalServerError)
        {
            // The full error goes to the log only; the client gets a generic message.
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
    }

    /// <summary>
    /// The status table. For 4xx errors <c>Detail</c> is the exception message (written for people);
    /// for 500 it is <c>null</c> so no internal details leak.
    /// </summary>
    public static (int Status, string Title, string? Detail) Map(Exception exception) => exception switch
    {
        DomainValidationException or InvalidSerialNumberException or InvalidOperatingRangeException
            => (StatusCodes.Status400BadRequest, "Invalid request", exception.Message),

        NotFoundException
            => (StatusCodes.Status404NotFound, "Not found", exception.Message),

        InvalidStatusTransitionException or DeviceDecommissionedException or ConflictException
            => (StatusCodes.Status409Conflict, "Conflict", exception.Message),

        // Two registrations with the same serial racing past the service's own check: the unique index stops the second one.
        DbUpdateException when IsDuplicateSerialNumber(exception)
            => (StatusCodes.Status409Conflict, "Conflict", "A device with this serial number already exists."),

        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null),
    };

    // SQL Server names the index (IX_DeviceAssets_SerialNumber), SQLite names the column (DeviceAssets.SerialNumber):
    // both contain "SerialNumber". Any other database error stays a 500 so real bugs are not hidden.
    private static bool IsDuplicateSerialNumber(Exception exception) =>
        exception.InnerException?.Message.Contains("SerialNumber", StringComparison.Ordinal) == true;
}
