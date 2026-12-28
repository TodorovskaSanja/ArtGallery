using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class ArtworkDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public ArtworkCategory Category { get; set; }

    public string Description { get; set; }

    public string Year { get; set; }

    public string ImageURL { get; set; }

    public ArtworkStatus Status { get; set; }

    public int Price { get; set; }

    public Guid? ArtistId { get; set; }

    public string ArtistName { get; set; }

    public static ArtworkDto From(Artwork artwork) => new()
    {
        Id = artwork.Id,
        Name = artwork.Name,
        Category = artwork.Category,
        Description = artwork.Description,
        Year = artwork.Year,
        ImageURL = artwork.ImageURL,
        Status = artwork.Status,
        Price = artwork.Price,
        ArtistId = artwork.ArtistId,
        ArtistName = artwork.ArtistName
    };
}

// Body for creating or updating an artwork. Status can only be NotForSale or ForSale.
public class SaveArtworkDto
{
    [Required]
    public string Name { get; set; }

    [Required]
    public ArtworkCategory Category { get; set; }

    [Required]
    public string Description { get; set; }

    [Required]
    public string Year { get; set; }

    public string ImageURL { get; set; }

    public ArtworkStatus Status { get; set; }

    [Range(0, int.MaxValue - 1)]
    public int Price { get; set; }

    public Artwork ToModel(Guid id = default) => new()
    {
        Id = id,
        Name = Name,
        Category = Category,
        Description = Description,
        Year = Year,
        ImageURL = ImageURL,
        Status = Status,
        Price = Price
    };
}

public class SellArtworkDto
{
    [Range(1, int.MaxValue - 1)]
    public int Price { get; set; }
}
