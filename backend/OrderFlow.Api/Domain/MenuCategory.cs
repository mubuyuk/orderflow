namespace OrderFlow.Api.Domain;

public class MenuCategory
{
    public int Id { get; set; }

    /// <summary>Stable key that links the row to its entry in menu.json.</summary>
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public List<Product> Products { get; set; } = [];
}
