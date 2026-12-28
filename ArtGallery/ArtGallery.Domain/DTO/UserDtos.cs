using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class UserDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string Surname { get; set; }

    public string Email { get; set; }

    public string ImageURL { get; set; }

    public static UserDto From(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Surname = user.Surname,
        Email = user.Email,
        ImageURL = user.ImageURL
    };
}

public class UpdateUserDto
{
    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    public string ImageURL { get; set; }
}
