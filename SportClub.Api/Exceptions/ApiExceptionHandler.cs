using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Exceptions;

// Turns ApiException from services into a ProblemDetails (RFC 9457) response:
//   { "status": 409, "detail": "<English message>", "code": "USERNAME_TAKEN",
//     "args": { "username": "somchai" }, "traceId": "..." }
// so controllers need no try/catch. Anything else falls through to the default 500.
public class ApiExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public ApiExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A row changed between being loaded and saved (the version concurrency token).
        if (exception is DbUpdateConcurrencyException) exception = CommonErrors.ConcurrentUpdate();
        if (exception is not ApiException apiException) return false;
        return await WriteAsync(_problemDetailsService, httpContext, apiException);
    }

    // Also for errors that don't come as an exception (the rate limiter's).
    public static ValueTask<bool> WriteAsync(IProblemDetailsService problemDetailsService, HttpContext httpContext, ApiException apiException)
    {
        var problem = new ProblemDetails
        {
            Status = apiException.Definition.Status,
            Detail = apiException.Message
        };
        problem.Extensions["code"] = apiException.Definition.Code;
        problem.Extensions["args"] = apiException.Args;

        httpContext.Response.StatusCode = apiException.Definition.Status;
        return problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = apiException
        });
    }
}
