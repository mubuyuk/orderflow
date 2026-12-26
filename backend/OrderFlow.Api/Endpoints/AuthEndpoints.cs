using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using OrderFlow.Api.Security;

namespace OrderFlow.Api.Endpoints;

public record LoginRequest(string? Username, string? Password);
public record StaffResponse(string Username);
public record CsrfTokenResponse(string Token);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        // The token is bound to the current user, so clients must fetch a new one after login and logout.
        auth.MapGet("/csrf-token", (HttpContext context, IAntiforgery antiforgery) =>
            new CsrfTokenResponse(antiforgery.GetAndStoreTokens(context).RequestToken!));

        auth.MapPost("/login", async (LoginRequest request, SignInManager<IdentityUser> signInManager) =>
        {
            var result = await signInManager.PasswordSignInAsync(
                request.Username ?? "",
                request.Password ?? "",
                isPersistent: false,
                lockoutOnFailure: true);

            // The same answer for unknown users, wrong passwords and locked accounts avoids leaking which one it was.
            return result.Succeeded
                ? Results.NoContent()
                : Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Fel användarnamn eller lösenord, eller tillfälligt låst konto.");
        }).AddEndpointFilter<AntiforgeryFilter>().RequireRateLimiting(SecuritySetup.LoginRateLimit);

        auth.MapPost("/logout", async (SignInManager<IdentityUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization().AddEndpointFilter<AntiforgeryFilter>();

        auth.MapGet("/me", (ClaimsPrincipal user) => new StaffResponse(user.Identity!.Name!)).RequireAuthorization();
    }
}
