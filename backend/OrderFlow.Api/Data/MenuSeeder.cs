using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Data;

public record MenuFile(List<MenuFileCategory> Categories);
public record MenuFileCategory(string Slug, string Name, string? Description, List<MenuFileProduct> Products);
public record MenuFileProduct(string Slug, string Name, string? Description, decimal Price);

/// <summary>
/// Synchronizes the menu tables with menu.json, which is the source of truth for the menu.
/// Rows are matched by slug. Products missing from the file are hidden rather than deleted,
/// because existing orders refer to them.
/// </summary>
public static class MenuSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static async Task SyncFromFileAsync(OrderFlowDbContext db, string path)
    {
        await using var stream = File.OpenRead(path);
        var menu = await JsonSerializer.DeserializeAsync<MenuFile>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Menu file '{path}' is empty.");

        await SyncAsync(db, menu);
    }

    public static async Task SyncAsync(OrderFlowDbContext db, MenuFile menu)
    {
        var categories = await db.MenuCategories.ToDictionaryAsync(c => c.Slug);
        var products = await db.Products.ToDictionaryAsync(p => p.Slug);

        foreach (var product in products.Values)
        {
            product.IsAvailable = false;
        }

        foreach (var (categoryIndex, categoryEntry) in menu.Categories.Index())
        {
            if (!categories.TryGetValue(categoryEntry.Slug, out var category))
            {
                category = new MenuCategory { Slug = categoryEntry.Slug, Name = categoryEntry.Name };
                db.MenuCategories.Add(category);
            }

            category.Name = categoryEntry.Name;
            category.Description = categoryEntry.Description;
            category.SortOrder = categoryIndex;

            foreach (var (productIndex, productEntry) in categoryEntry.Products.Index())
            {
                if (!products.TryGetValue(productEntry.Slug, out var product))
                {
                    product = new Product { Slug = productEntry.Slug, Name = productEntry.Name };
                    db.Products.Add(product);
                }

                product.Name = productEntry.Name;
                product.Description = productEntry.Description;
                product.Price = productEntry.Price;
                product.SortOrder = productIndex;
                product.IsAvailable = true;
                product.Category = category;
            }
        }

        await db.SaveChangesAsync();
    }
}
