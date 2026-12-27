using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Services;

public partial class OrderService(OrderFlowDbContext db, TimeProvider clock)
{
    public const int MaxQuantityPerProduct = 50;
    public const int MaxOrderLines = 50;
    private const int MaxNameLength = 100;
    private const int MaxReadyOrdersShown = 100;

    /// <summary>Validates and saves an order. Returns either the order or validation errors by field.</summary>
    public async Task<(Order? Order, Dictionary<string, string[]> Errors)> CreateAsync(CreateOrderRequest request)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return (null, errors);
        }

        var quantities = request.Items!.ToDictionary(i => i!.ProductId, i => i!.Quantity);
        var products = await db.Products
            .Where(p => p.IsAvailable && quantities.Keys.Contains(p.Id))
            .OrderBy(p => p.Category!.SortOrder).ThenBy(p => p.SortOrder)
            .ToListAsync();

        if (products.Count != quantities.Count)
        {
            errors["items"] = ["En eller flera produkter finns inte längre på menyn."];
            return (null, errors);
        }

        var order = Order.Create(
            request.CustomerName!.Trim(),
            request.PhoneNumber!.Trim(),
            products.Select(p => (p, quantities[p.Id])),
            clock.GetUtcNow());

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return (order, errors);
    }

    /// <summary>Lists received orders oldest first, or the most recently finished orders.</summary>
    public Task<List<Order>> ListAsync(OrderStatus status)
    {
        var orders = db.Orders.AsNoTracking().Include(o => o.Items).Where(o => o.Status == status);

        return status == OrderStatus.Ready
            ? orders.OrderByDescending(o => o.ReadyAt).ThenByDescending(o => o.Id).Take(MaxReadyOrdersShown).ToListAsync()
            : orders.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id).ToListAsync();
    }

    /// <summary>Marks an order as ready. Returns null when the order does not exist.</summary>
    public async Task<Order?> MarkReadyAsync(int orderNumber)
    {
        var order = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderNumber);
        if (order is null)
        {
            return null;
        }

        order.MarkReady(clock.GetUtcNow());
        await db.SaveChangesAsync();
        return order;
    }

    private static Dictionary<string, string[]> Validate(CreateOrderRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var name = request.CustomerName?.Trim() ?? "";
        if (name.Length is 0 or > MaxNameLength || name.Any(char.IsControl))
        {
            errors["customerName"] = [$"Ange ett namn på högst {MaxNameLength} tecken."];
        }

        if (!PhoneNumberPattern().IsMatch(request.PhoneNumber?.Trim() ?? ""))
        {
            errors["phoneNumber"] = ["Ange ett giltigt telefonnummer, till exempel 070-174 06 05."];
        }

        var items = request.Items;
        if (items is null or { Count: 0 })
        {
            errors["items"] = ["Varukorgen är tom."];
        }
        else if (items.Count > MaxOrderLines || items.Any(i => i is null))
        {
            errors["items"] = ["Beställningen innehåller ogiltiga rader."];
        }
        else if (items.Any(i => i!.Quantity is < 1 or > MaxQuantityPerProduct))
        {
            errors["items"] = [$"Antalet per produkt måste vara mellan 1 och {MaxQuantityPerProduct}."];
        }
        else if (items.DistinctBy(i => i!.ProductId).Count() != items.Count)
        {
            errors["items"] = ["Samma produkt får bara förekomma på en rad."];
        }

        return errors;
    }

    // An optional plus sign and 7-15 digits, optionally separated by single spaces or hyphens. Max 20 characters.
    [GeneratedRegex(@"^(?=.{7,20}\z)\+?[0-9](?:[ -]?[0-9]){6,14}\z")]
    private static partial Regex PhoneNumberPattern();
}
