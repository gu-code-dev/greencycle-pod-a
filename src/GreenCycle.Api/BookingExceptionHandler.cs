using GreenCycle.Application.Pickups;

using Microsoft.AspNetCore.Diagnostics;

namespace GreenCycle.Api;

public sealed class BookingExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BookingException error)
            return false;

        await Results.Problem(
            detail: error.Message,
            statusCode: error.StatusCode,
            extensions: new Dictionary<string, object?> { ["otherWindows"] = error.OtherWindows })
            .ExecuteAsync(httpContext);
        return true;
    }
}