namespace OrderFlow.Api.Domain;

public class Order
{
    /// <summary>Also used as the order number shown to customers and staff.</summary>
    public int Id { get; private set; }
    public string CustomerName { get; private set; } = "";
    public string PhoneNumber { get; private set; } = "";
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadyAt { get; private set; }
    public List<OrderItem> Items { get; private set; } = [];

    /// <summary>Creates an order and calculates its total from current product prices.</summary>
    public static Order Create(
        string customerName,
        string phoneNumber,
        IEnumerable<(Product Product, int Quantity)> lines,
        DateTimeOffset createdAt)
    {
        var items = lines.Select(line => new OrderItem(line.Product, line.Quantity)).ToList();

        return new Order
        {
            CustomerName = customerName,
            PhoneNumber = phoneNumber,
            Status = OrderStatus.Received,
            CreatedAt = createdAt,
            Items = items,
            TotalAmount = items.Sum(item => item.LineTotal)
        };
    }

    /// <summary>Marks the order as ready. Repeated calls keep the original timestamp.</summary>
    public void MarkReady(DateTimeOffset readyAt)
    {
        if (Status == OrderStatus.Ready)
        {
            return;
        }

        Status = OrderStatus.Ready;
        ReadyAt = readyAt;
    }
}
