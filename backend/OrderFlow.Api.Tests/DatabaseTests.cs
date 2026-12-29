using System.Data.Common;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Tests;

/// <summary>Behavior that depends on the database engine: migrations, constraints and generated values.</summary>
[Collection(ApiCollection.Name)]
public class DatabaseTests(ApiFixture api)
{
    [Fact]
    public async Task Tests_run_against_the_selected_database()
    {
        var (sql, product) = ApiFixture.DatabaseProvider == DatabaseSetup.SqlServer
            ? ("SELECT @@VERSION AS \"Value\"", "Microsoft SQL Server")
            : ("SELECT version() AS \"Value\"", "PostgreSQL");

        var version = await api.QueryAsync(db => db.Database.SqlQueryRaw<string>(sql).SingleAsync());

        Assert.StartsWith(product, version);
    }

    [Fact]
    public async Task All_migrations_are_applied_and_match_the_model()
    {
        var (applied, pending, modelHasChanged) = await api.QueryAsync(async db => (
            await db.Database.GetAppliedMigrationsAsync(),
            await db.Database.GetPendingMigrationsAsync(),
            db.Database.HasPendingModelChanges()));

        Assert.NotEmpty(applied);
        Assert.Empty(pending);
        Assert.False(modelHasChanged, "The model has changed. Add a migration for every database provider, see README.md.");
    }

    [Fact]
    public void First_order_number_is_1001() => Assert.Equal(1001, api.FirstOrderNumber);

    [Fact]
    public async Task Order_lines_keep_the_menu_order()
    {
        // The slugs are in menu order. Several rows are inserted at once, which the databases do in different ways.
        string[] slugs = ["margherita", "vesuvio", "hawaii", "halvmanen", "pizzasallad", "lask-33"];
        var products = await api.QueryAsync(db => db.Products.Where(p => slugs.Contains(p.Slug)).ToDictionaryAsync(p => p.Slug));

        var response = await api.CreateClient().PostAsJsonAsync("/api/orders", new
        {
            customerName = "Test Testsson",
            phoneNumber = "070-174 06 05",
            items = slugs.Reverse().Select(slug => new { productId = products[slug].Id, quantity = 1 })
        });
        response.EnsureSuccessStatusCode();
        var number = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderNumber").GetInt32();

        var names = await api.QueryAsync(db => db.Orders
            .Where(o => o.Id == number)
            .SelectMany(o => o.Items)
            .OrderBy(i => i.Id)
            .Select(i => i.ProductName)
            .ToListAsync());
        Assert.Equal(slugs.Select(slug => products[slug].Name), names);
    }

    [Fact]
    public async Task Negative_price_is_rejected_by_the_database()
    {
        var error = await Assert.ThrowsAnyAsync<DbException>(() => api.QueryAsync(db =>
            db.Products.Where(p => p.Slug == "vesuvio").ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, -1m))));

        Assert.Contains("CK_Products_Price", error.Message);
    }

    [Fact]
    public async Task Zero_quantity_is_rejected_by_the_database()
    {
        var error = await Assert.ThrowsAnyAsync<DbException>(() => api.QueryAsync(db =>
            db.Set<OrderItem>().ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, 0))));

        Assert.Contains("CK_OrderItems_Quantity", error.Message);
    }

    [Fact]
    public async Task Ordered_products_cannot_be_deleted()
    {
        await Assert.ThrowsAnyAsync<DbException>(() => api.QueryAsync(db =>
            db.Products.Where(p => p.Slug == ApiFixture.FirstOrderSlug).ExecuteDeleteAsync()));
    }

    [Fact]
    public async Task Slugs_are_unique_and_case_sensitive()
    {
        await api.QueryAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            db.MenuCategories.Add(new MenuCategory { Slug = "test-slug", Name = "A" });
            db.MenuCategories.Add(new MenuCategory { Slug = "TEST-SLUG", Name = "B" });
            await db.SaveChangesAsync();
            Assert.Equal("A", (await db.MenuCategories.SingleAsync(c => c.Slug == "test-slug")).Name);

            db.MenuCategories.Add(new MenuCategory { Slug = "test-slug", Name = "C" });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            return true;
        });
    }
}
