namespace OrderFlow.Api.Domain;

public class Product
{
    public int Id { get; set; }

    /// <summary>Stable key that links the row to its entry in menu.json.</summary>
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    /// <summary>Price in SEK including VAT.</summary>
    public decimal Price { get; set; }
    public int SortOrder { get; set; }

    /// <summary>False when the product has been removed from the menu. It can then no longer be ordered.</summary>
    public bool IsAvailable { get; set; } = true;
    public int CategoryId { get; set; }
    public MenuCategory? Category { get; set; }
}
