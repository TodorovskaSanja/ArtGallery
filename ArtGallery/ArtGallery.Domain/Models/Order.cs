using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;

namespace ArtGallery.Domain.Models;

public class Order : BaseEntity
{
    public Order()
    {
        Artworks = new List<Artwork>();
        OrderArtworks = new List<OrderArtwork>();
    }

    public Guid? UserId { get; set; }

    public User User { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address")]
    public string Email { get; set; }

    [Required]
    public string PhoneNumber { get; set; }

    [Required]
    public string Address { get; set; }

    [Required]
    public string City { get; set; }

    [Required]
    public string Country { get; set; }

    public ICollection<Artwork> Artworks { get; set; }

    public ShippingMethod ShippingMethod { get; set; }  // StandardDelivery, ExpressDelivery, Pickup

    public int ShippingPrice { get; set; }

    public int Total { get; set; }

    public DateTime WhenOrdered { get; set; }

    // snapshot of each purchased artwork at the time of ordering
    public ICollection<OrderArtwork> OrderArtworks { get; set; }
}