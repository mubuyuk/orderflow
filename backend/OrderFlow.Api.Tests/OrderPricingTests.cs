using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Tests;

public class OrderPricingTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static Product Product(string name, decimal price) => new() { Slug = name, Name = name, Price = price };

    [Fact]
    public void Two_Vesuvio_cost_220()
    {
        var order = Order.Create("Test Testsson", "070-174 06 05", [(Product("Vesuvio", 110m), 2)], Now);

        Assert.Equal(220m, order.TotalAmount);
    }

    [Fact]
    public void Total_is_the_sum_of_all_lines_including_decimals()
    {
        var order = Order.Create(
            "Test Testsson",
            "070-174 06 05",
            [(Product("Vesuvio", 110m), 2), (Product("Sås", 14.90m), 3)],
            Now);

        Assert.Equal(264.70m, order.TotalAmount);
    }

    [Fact]
    public void Order_keeps_name_and_price_when_the_product_changes()
    {
        var product = Product("Vesuvio", 110m);
        var order = Order.Create("Test Testsson", "070-174 06 05", [(product, 2)], Now);

        product.Name = "Vesuvio Deluxe";
        product.Price = 150m;

        var item = Assert.Single(order.Items);
        Assert.Equal(("Vesuvio", 110m, 220m), (item.ProductName, item.UnitPrice, item.LineTotal));
    }

    [Fact]
    public void Marking_a_ready_order_again_keeps_the_first_timestamp()
    {
        var order = Order.Create("Test Testsson", "070-174 06 05", [(Product("Vesuvio", 110m), 1)], Now);

        order.MarkReady(Now.AddMinutes(10));
        order.MarkReady(Now.AddMinutes(30));

        Assert.Equal(OrderStatus.Ready, order.Status);
        Assert.Equal(Now.AddMinutes(10), order.ReadyAt);
    }
}
