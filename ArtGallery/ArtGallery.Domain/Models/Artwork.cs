using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;

namespace ArtGallery.Domain.Models;

public class Artwork : BaseEntity
{
    [Required]
    public string Name { get; set; }

    public Guid? ArtistId { get; set; }

    public Artist Artist { get; set; }

    [Required]
    public ArtworkCategory Category { get; set; }    // Painting, Drawing, Photography, Sculpture, Print

    [Required]
    public string Description { get; set; }

    [Required]
    public string Year { get; set; }

    [Display(Name = "Image")]
    public string ImageURL { get; set; }

    public ArtworkStatus Status { get; set; }      // NotForSale, ForSale, Purchased

    [Range(0, int.MaxValue - 1)]
    public int Price { get; set; }

    public string ArtistName { get; set; }
}