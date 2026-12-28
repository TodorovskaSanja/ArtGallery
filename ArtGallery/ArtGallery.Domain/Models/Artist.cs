using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;

namespace ArtGallery.Domain.Models;

public class Artist : BaseEntity
{
    public Artist()
    {
        Artworks = new List<Artwork>();
        Events = new List<Event>();
    }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address")]
    public string Email { get; set; }

    [Required]
    public string Biography { get; set; }

    public ICollection<Artwork> Artworks { get; set; }

    public ICollection<Event> Events { get; set; }

    [Display(Name = "Profile picture")]
    public string ImageURL { get; set; }

    [Display(Name = "Number of followers")]
    [Range(0, int.MaxValue - 1)]
    public int NumFollowers { get; set; }
}