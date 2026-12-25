using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain;

namespace PetFeeder.Api.Controllers;

/// <summary>The one place that turns exceptions into HTTP answers. Anything unknown becomes a 500 without details.</summary>
public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        int? status = exception switch
        {
            DomainRuleException => StatusCodes.Status400BadRequest,
            NotAllowedException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => null
        };
        if (status is null) return false;

        context.Response.StatusCode = status.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Detail = exception.Message }
        });
    }
}
