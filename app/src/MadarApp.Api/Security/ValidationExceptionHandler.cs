using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace MadarApp.Api.Security;

internal sealed class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validation)
        {
            return false;
        }

        var errors = validation.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());
        await TypedResults.ValidationProblem(errors).ExecuteAsync(httpContext);
        return true;
    }
}
