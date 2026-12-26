using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Tests;

[Collection(ApiCollection.Name)]
public class OrderApiTests(ApiFixture api)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _customer = api.CreateClient();

    private Task<int> ProductIdAsync(string slug) =>
        api.QueryAsync(db => db.Products.Where(p => p.Slug == slug).Select(p => p.Id).SingleAsync());

    private Task<int> CountOrdersAsync() => api.QueryAsync(db => db.Orders.CountAsync());

    private async Task<OrderResponse> PlaceOrderAsync(string slug = "vesuvio", int quantity = 1)
    {
        var response = await _customer.PostAsJsonAsync("/api/orders", new
        {
            customerName = "Test Testsson",
            phoneNumber = "070-174 06 05",
            items = new[] { new { productId = await ProductIdAsync(slug), quantity } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<OrderResponse>(Json))!;
    }

    private async Task AssertRejectedAsync(object body, string expectedErrorField)
    {
        var ordersBefore = await CountOrdersAsync();

        var response = await _customer.PostAsJsonAsync("/api/orders", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(expectedErrorField, problem!.Errors.Keys);
        Assert.Equal(ordersBefore, await CountOrdersAsync());
    }

    [Fact]
    public async Task Order_goes_from_customer_to_ready_and_is_saved()
    {
        var placed = await PlaceOrderAsync("vesuvio", 2);
        Assert.Equal(220m, placed.TotalAmount);
        Assert.True(placed.OrderNumber >= 1001);

        var staff = await api.CreateStaffClientAsync();
        var received = await staff.GetFromJsonAsync<List<OrderResponse>>("/api/admin/orders?status=Received", Json);
        var listed = Assert.Single(received!, o => o.OrderNumber == placed.OrderNumber);
        var item = Assert.Single(listed.Items);
        Assert.Equal(("Vesuvio", 110m, 2), (item.ProductName, item.UnitPrice, item.Quantity));

        var response = await ApiFixture.PostWithCsrfAsync(staff, $"/api/admin/orders/{placed.OrderNumber}/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var saved = await api.QueryAsync(db =>
            db.Orders.Include(o => o.Items).SingleAsync(o => o.Id == placed.OrderNumber));
        Assert.Equal(OrderStatus.Ready, saved.Status);
        Assert.NotNull(saved.ReadyAt);
        Assert.Equal(220m, saved.TotalAmount);

        received = await staff.GetFromJsonAsync<List<OrderResponse>>("/api/admin/orders?status=Received", Json);
        var ready = await staff.GetFromJsonAsync<List<OrderResponse>>("/api/admin/orders?status=Ready", Json);
        Assert.DoesNotContain(received!, o => o.OrderNumber == placed.OrderNumber);
        Assert.Contains(ready!, o => o.OrderNumber == placed.OrderNumber);
    }

    [Fact]
    public async Task Prices_sent_by_the_client_are_ignored()
    {
        var response = await _customer.PostAsJsonAsync("/api/orders", new
        {
            customerName = "Test Testsson",
            phoneNumber = "070-174 06 05",
            totalAmount = 1,
            items = new[] { new { productId = await ProductIdAsync("vesuvio"), quantity = 2, unitPrice = 0.5, price = 0.5 } }
        });

        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(Json);
        Assert.Equal(220m, order!.TotalAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(OrderService.MaxQuantityPerProduct + 1)]
    [InlineData(int.MaxValue)]
    public async Task Invalid_quantity_is_rejected(int quantity) => await AssertRejectedAsync(new
    {
        customerName = "Test Testsson",
        phoneNumber = "070-174 06 05",
        items = new[] { new { productId = await ProductIdAsync("vesuvio"), quantity } }
    }, "items");

    [Fact]
    public async Task Unknown_product_rejects_the_whole_order() => await AssertRejectedAsync(new
    {
        customerName = "Test Testsson",
        phoneNumber = "070-174 06 05",
        items = new[]
        {
            new { productId = await ProductIdAsync("vesuvio"), quantity = 1 },
            new { productId = 999_999, quantity = 1 }
        }
    }, "items");

    [Fact]
    public async Task Duplicate_product_lines_are_rejected()
    {
        var line = new { productId = await ProductIdAsync("vesuvio"), quantity = 1 };
        await AssertRejectedAsync(
            new { customerName = "Test Testsson", phoneNumber = "070-174 06 05", items = new[] { line, line } },
            "items");
    }

    [Fact]
    public async Task Empty_and_missing_items_are_rejected()
    {
        await AssertRejectedAsync(
            new { customerName = "Test Testsson", phoneNumber = "070-174 06 05", items = Array.Empty<object>() }, "items");
        await AssertRejectedAsync(new { customerName = "Test Testsson", phoneNumber = "070-174 06 05" }, "items");
        await AssertRejectedAsync(
            new { customerName = "Test Testsson", phoneNumber = "070-174 06 05", items = new object?[] { null } }, "items");
    }

    [Theory]
    [InlineData("", "070-174 06 05", "customerName")]
    [InlineData("   ", "070-174 06 05", "customerName")]
    [InlineData("Test Testsson", "", "phoneNumber")]
    [InlineData("Test Testsson", "ring mig", "phoneNumber")]
    [InlineData("Test Testsson", "123", "phoneNumber")]
    public async Task Invalid_customer_details_are_rejected(string customerName, string phoneNumber, string field) =>
        await AssertRejectedAsync(new
        {
            customerName,
            phoneNumber,
            items = new[] { new { productId = await ProductIdAsync("vesuvio"), quantity = 1 } }
        }, field);

    [Fact]
    public async Task Marking_an_unknown_order_returns_404()
    {
        var staff = await api.CreateStaffClientAsync();

        var response = await ApiFixture.PostWithCsrfAsync(staff, "/api/admin/orders/999999/ready");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Menu_sync_updates_prices_and_hides_removed_products_without_changing_orders()
    {
        static MenuFile Menu(params MenuFileProduct[] products) =>
            new([new MenuFileCategory("testkategori", "Testkategori", null, [.. products])]);

        // Everything happens in a transaction that is rolled back, so other tests keep the regular menu.
        await api.QueryAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            await MenuSeeder.SyncAsync(db, Menu(
                new MenuFileProduct("test-a", "A", null, 50m),
                new MenuFileProduct("test-b", "B", null, 60m)));
            var a = await db.Products.SingleAsync(p => p.Slug == "test-a");
            var order = Order.Create("Test Testsson", "070-174 06 05", [(a, 1)], DateTimeOffset.UtcNow);
            db.Orders.Add(order);
            await db.SaveChangesAsync();

            await MenuSeeder.SyncAsync(db, Menu(new MenuFileProduct("test-a", "A ny", null, 75m)));
            db.ChangeTracker.Clear();

            var available = await db.Products.Where(p => p.IsAvailable).ToListAsync();
            var product = Assert.Single(available);
            Assert.Equal((a.Id, "A ny", 75m), (product.Id, product.Name, product.Price));

            var savedOrder = await db.Orders.Include(o => o.Items).SingleAsync(o => o.Id == order.Id);
            Assert.Equal(("A", 50m), (savedOrder.Items[0].ProductName, savedOrder.Items[0].UnitPrice));
            return true;
        });
    }
}
