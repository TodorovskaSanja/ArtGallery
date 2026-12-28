using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class ArtistDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string Surname { get; set; }

    public string Email { get; set; }

    public string Biography { get; set; }

    public string ImageURL { get; set; }

    public int NumFollowers { get; set; }

    public int ArtworkCount { get; set; }

    public int EventCount { get; set; }

    public static ArtistDto From(Artist artist) => new()
    {
        Id = artist.Id,
        Name = artist.Name,
        Surname = artist.Surname,
        Email = artist.Email,
        Biography = artist.Biography,
        ImageURL = artist.ImageURL,
        NumFollowers = artist.NumFollowers,
        ArtworkCount = artist.Artworks?.Count ?? 0,
        EventCount = artist.Events?.Count ?? 0
    };

    public static ArtistDto From(ArtistListItem item)
    {
        var dto = From(item.Artist);
        dto.ArtworkCount = item.ArtworkCount;
        dto.EventCount = item.EventCount;
        return dto;
    }
}

// An artist with the number of their artworks and events, counted by the database
// (for the artist lists, which only show the counts, not the artworks themselves).
public record ArtistListItem(Artist Artist, int ArtworkCount, int EventCount);

public class UpdateArtistDto
{
    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    [Required]
    public string Biography { get; set; }

    public string ImageURL { get; set; }
}

// Short artist info, e.g. for the list of artists a user follows.
public class ArtistSummaryDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string Surname { get; set; }

    public string ImageURL { get; set; }

    public int NumFollowers { get; set; }

    public static ArtistSummaryDto From(Artist artist) => new()
    {
        Id = artist.Id,
        Name = artist.Name,
        Surname = artist.Surname,
        ImageURL = artist.ImageURL,
        NumFollowers = artist.NumFollowers
    };
}
