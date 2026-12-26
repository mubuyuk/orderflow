using OrderFlow.Api.Domain;
using OrderFlow.Api.Security;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // Every account is a staff account, so being logged in is enough. New endpoints in this group are protected too.
        var admin = app.MapGroup("/api/admin").RequireAuthorization();

        admin.MapGet("/orders", async (OrderStatus status, OrderService orders) =>
            (await orders.ListAsync(status)).Select(OrderResponse.From));

        admin.MapPost("/orders/{orderNumber:int}/ready", async (int orderNumber, OrderService orders) =>
        {
            var order = await orders.MarkReadyAsync(orderNumber);
            return order is null ? Results.NotFound() : Results.Ok(OrderResponse.From(order));
        }).AddEndpointFilter<AntiforgeryFilter>();
    }
}
