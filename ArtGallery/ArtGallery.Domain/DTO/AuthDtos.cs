using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Enums;

namespace ArtGallery.Domain.DTO;

public class LoginDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }
}

public class RegisterDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string Password { get; set; }

    // User (art lover / collector) or Artist. Admin accounts can't be created through the API.
    [Required]
    public Role AccountType { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    // Required for artists, ignored for users.
    public string Biography { get; set; }

    public string ImageURL { get; set; }
}

public class AuthResponseDto
{
    public string Token { get; set; }

    public DateTime ExpiresAt { get; set; }

    public string Email { get; set; }

    public IList<string> Roles { get; set; }

    // Id of the User or Artist profile (null for admins).
    public Guid? ProfileId { get; set; }
}

public class CurrentUserDto
{
    public string Email { get; set; }

    public IList<string> Roles { get; set; }

    public Guid? ProfileId { get; set; }

    // "User", "Artist" or null for admins.
    public string ProfileType { get; set; }
}
