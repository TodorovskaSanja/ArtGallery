using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;

namespace ArtGallery.Domain.Models;

public class User : BaseEntity
{
    public User()
    {
        Tickets = new List<Ticket>();
        Cart = new List<Artwork>();
        PurchasedArtworks = new List<Artwork>();
        FavoriteArtworks = new List<Artwork>();
        FollowedArtists = new List<Artist>();
        Orders = new List<Order>();
    }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address")]
    public string Email { get; set; }

    [Display(Name = "Profile picture")]
    public string ImageURL { get; set; }

    public ICollection<Ticket> Tickets { get; set; }

    public ICollection<Artwork> Cart { get; set; }

    public ICollection<Artwork> PurchasedArtworks { get; set; }

    public ICollection<Artwork> FavoriteArtworks { get; set; }

    public ICollection<Artist> FollowedArtists { get; set; }

    public ICollection<Order> Orders { get; set; }
}