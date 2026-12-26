using Microsoft.AspNetCore.Antiforgery;

namespace OrderFlow.Api.Security;

/// <summary>
/// Requires a valid CSRF token header. The built-in antiforgery middleware only validates
/// form posts, so JSON endpoints that rely on the staff cookie use this filter.
/// </summary>
public class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public const string HeaderName = "X-CSRF-TOKEN";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Ogiltig eller saknad CSRF-token.");
        }

        return await next(context);
    }
}
