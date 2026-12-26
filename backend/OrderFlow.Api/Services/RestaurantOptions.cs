using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Api.Services;

/// <summary>The restaurant's public profile, bound from the "Restaurant" configuration section.</summary>
public class RestaurantOptions
{
    public const string SectionName = "Restaurant";

    [Required]
    public string Name { get; set; } = "";
    public string Tagline { get; set; } = "";
    public string Description { get; set; } = "";

    [Required]
    public string Address { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string City { get; set; } = "";

    [Required]
    public string PhoneNumber { get; set; } = "";

    [Range(1, 240)]
    public int PickupEstimateMinutes { get; set; }
    public string AllergyInfo { get; set; } = "";
    public List<OpeningHours> OpeningHours { get; set; } = [];
}

public class OpeningHours
{
    public string Days { get; set; } = "";
    public string Hours { get; set; } = "";
}
