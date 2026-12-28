using System.Security.Claims;
using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    [Route("api/auth")]
    public class AuthApiController : ApiControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly IUserService _userService;
        private readonly IArtistService _artistService;

        public AuthApiController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            IUserService userService,
            IArtistService artistService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _userService = userService;
            _artistService = artistService;
        }

        // Logs in and returns a bearer token.
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return ApiProblem(StatusCodes.Status401Unauthorized, "Invalid email or password.");
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: false);
            if (result.IsLockedOut)
            {
                return ApiProblem(StatusCodes.Status423Locked, "This account is locked out. Try again later.");
            }
            if (!result.Succeeded)
            {
                return ApiProblem(StatusCodes.Status401Unauthorized, "Invalid email or password.");
            }

            return await BuildResponseAsync(user);
        }

        // Registers a User (art lover / collector) or an Artist and returns a bearer token.
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            if (dto.AccountType != Role.User && dto.AccountType != Role.Artist)
            {
                ModelState.AddModelError(nameof(dto.AccountType), "AccountType must be User or Artist.");
            }
            if (dto.AccountType == Role.Artist && string.IsNullOrWhiteSpace(dto.Biography))
            {
                ModelState.AddModelError(nameof(dto.Biography), "Biography is required for artists.");
            }
            if (dto.AccountType == Role.User && string.IsNullOrWhiteSpace(dto.Surname))
            {
                ModelState.AddModelError(nameof(dto.Surname), "Surname is required for users.");
            }
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            if (await _userManager.FindByEmailAsync(dto.Email) != null)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "An account with this email already exists.");
            }

            var user = new ApplicationUser { UserName = dto.Email, Email = dto.Email };
            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(nameof(dto.Password), error.Description);
                }
                return ValidationProblem(ModelState);
            }

            if (dto.AccountType == Role.Artist)
            {
                _artistService.Create(new Artist
                {
                    Name = dto.Name,
                    Surname = dto.Surname,
                    Email = dto.Email,
                    Biography = dto.Biography,
                    ImageURL = dto.ImageURL
                });
            }
            else
            {
                _userService.Create(new User
                {
                    Name = dto.Name,
                    Surname = dto.Surname,
                    Email = dto.Email,
                    ImageURL = dto.ImageURL
                });
            }

            await _userManager.AddToRoleAsync(user, dto.AccountType.ToString());

            var response = await BuildResponseAsync(user);
            return CreatedAtAction(nameof(Me), null, response);
        }

        // Who am I? Returns the email, roles and profile of the token's owner.
        [HttpGet("me")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<CurrentUserDto> Me()
        {
            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
            var (profileId, profileType) = FindProfile(CurrentEmail, roles);

            return new CurrentUserDto
            {
                Email = CurrentEmail,
                Roles = roles,
                ProfileId = profileId,
                ProfileType = profileType
            };
        }

        private async Task<AuthResponseDto> BuildResponseAsync(ApplicationUser user)
        {
            var (token, expiresAt) = await _tokenService.CreateTokenAsync(user);
            var roles = await _userManager.GetRolesAsync(user);

            return new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                Email = user.Email,
                Roles = roles,
                ProfileId = FindProfile(user.Email, roles).ProfileId
            };
        }

        private (Guid? ProfileId, string ProfileType) FindProfile(string email, IEnumerable<string> roles)
        {
            var roleList = roles.ToList();

            if (roleList.Contains(ArtistRole))
            {
                return (_artistService.GetByEmail(email)?.Id, ArtistRole);
            }
            if (roleList.Contains(UserRole))
            {
                return (_userService.GetByEmail(email)?.Id, UserRole);
            }
            return (null, null);
        }
    }
}
