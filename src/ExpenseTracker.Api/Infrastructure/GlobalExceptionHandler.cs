using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace ExpenseTracker.Api.Infrastructure;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger, 
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int status;
        string title;
        
        if (exception is DbUpdateException {InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }})
        {
            status = StatusCodes.Status409Conflict;
            title = "That item already exists.";
        }
        else if (exception is BadHttpRequestException badRequest)
        {
            status = badRequest.StatusCode;   // e.g. 413 when the body is too large
            title = "The request could not be processed.";
        }
        else
        {
            logger.LogError(exception, "Unhandled exception");
            status = StatusCodes.Status500InternalServerError;
            title = "An unexpected error occurred.";
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = status, Title = title }
        });
    }
}