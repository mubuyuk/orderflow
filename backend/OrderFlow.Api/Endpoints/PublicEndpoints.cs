using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrderFlow.Api.Data;
using OrderFlow.Api.Security;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Endpoints;

public record MenuCategoryResponse(int Id, string Slug, string Name, string? Description, List<MenuProductResponse> Products);
public record MenuProductResponse(int Id, string Name, string? Description, decimal Price);

public static class PublicEndpoints
{
    public static void MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/restaurant", (IOptions<RestaurantOptions> options) => options.Value);

        app.MapGet("/api/menu", (OrderFlowDbContext db) => db.MenuCategories
            .Where(c => c.Products.Any(p => p.IsAvailable))
            .OrderBy(c => c.SortOrder)
            .Select(c => new MenuCategoryResponse(
                c.Id,
                c.Slug,
                c.Name,
                c.Description,
                c.Products
                    .Where(p => p.IsAvailable)
                    .OrderBy(p => p.SortOrder)
                    .Select(p => new MenuProductResponse(p.Id, p.Name, p.Description, p.Price))
                    .ToList()))
            .ToListAsync());

        // Anonymous and independent of cookies, so there is no session for a CSRF attack to abuse.
        app.MapPost("/api/orders", async (CreateOrderRequest request, OrderService orders) =>
        {
            var (order, errors) = await orders.CreateAsync(request);
            return order is null
                ? Results.ValidationProblem(errors, title: "Beställningen kunde inte skickas.")
                : Results.Json(OrderResponse.From(order), statusCode: StatusCodes.Status201Created);
        }).RequireRateLimiting(SecuritySetup.OrderRateLimit);
    }
}
