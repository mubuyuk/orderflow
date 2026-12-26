using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Services;

// Requests contain no prices. The backend always looks them up in the database.
public record CreateOrderRequest(string? CustomerName, string? PhoneNumber, List<CreateOrderItem?>? Items);
public record CreateOrderItem(int ProductId, int Quantity);

public record OrderItemResponse(string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderResponse(
    int OrderNumber,
    string CustomerName,
    string PhoneNumber,
    OrderStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadyAt,
    List<OrderItemResponse> Items)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.CustomerName,
        order.PhoneNumber,
        order.Status,
        order.TotalAmount,
        order.CreatedAt,
        order.ReadyAt,
        order.Items
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemResponse(i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
            .ToList());
}
