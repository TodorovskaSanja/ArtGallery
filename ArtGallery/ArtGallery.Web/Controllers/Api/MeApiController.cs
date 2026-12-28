using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    // The calling art lover / collector: profile, cart, favourites, followed artists and checkout.
    [Route("api/me")]
    [Authorize(Roles = UserRole)]
    public class MeApiController : ApiControllerBase
    {
        private readonly IUserService _userService;
        private readonly IArtworkService _artworkService;
        private readonly IArtistService _artistService;
        private readonly UserManager<ApplicationUser> _userManager;

        public MeApiController(
            IUserService userService,
            IArtworkService artworkService,
            IArtistService artistService,
            UserManager<ApplicationUser> userManager)
        {
            _userService = userService;
            _artworkService = artworkService;
            _artistService = artistService;
            _userManager = userManager;
        }

        // ---------- Profile ----------

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<UserDto> Get()
        {
            var user = _userService.GetByEmail(CurrentEmail);
            if (user == null) return NoProfile();

            return UserDto.From(user);
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public IActionResult Update(UpdateUserDto dto)
        {
            var user = _userService.GetByEmail(CurrentEmail);
            if (user == null) return NoProfile();

            _userService.Update(new User
            {
                Id = user.Id,
                Name = dto.Name,
                Surname = dto.Surname,
                ImageURL = dto.ImageURL
            });

            return NoContent();
        }

        // Deletes the caller's profile and login. Orders and tickets are kept but unlinked.
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete()
        {
            var email = CurrentEmail;
            if (_userService.GetByEmail(email) == null) return NoProfile();

            var identityUser = await _userManager.FindByEmailAsync(email);
            _userService.DeleteProfile(email);
            if (identityUser != null)
            {
                await _userManager.DeleteAsync(identityUser);
            }

            return NoContent();
        }

        // ---------- Cart ----------

        [HttpGet("cart")]
        public ActionResult<CartDto> GetCart()
        {
            var user = CurrentUserWithCart();
            if (user == null) return NoProfile();

            return new CartDto
            {
                Items = user.Cart.Select(ArtworkDto.From).ToList(),
                Subtotal = user.Cart.Where(a => a.Status == ArtworkStatus.ForSale).Sum(a => a.Price)
            };
        }

        [HttpPost("cart/{artworkId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult AddToCart(Guid artworkId)
        {
            var artwork = _artworkService.GetById(artworkId);
            if (artwork == null) return NotFound();
            if (artwork.Status != ArtworkStatus.ForSale)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "Only artworks that are for sale can be added to the cart.");
            }

            _userService.AddToCart(CurrentEmail, artworkId);
            return NoContent();
        }

        [HttpDelete("cart/{artworkId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult RemoveFromCart(Guid artworkId)
        {
            var user = CurrentUserWithCart();
            if (user == null) return NoProfile();
            if (user.Cart.All(a => a.Id != artworkId)) return NotFound();

            _userService.RemoveFromCart(CurrentEmail, artworkId);
            return NoContent();
        }

        // Buys everything in the cart that is still for sale. Shipping price and total are calculated by the server.
        [HttpPost("checkout")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<OrderDto> Checkout(CheckoutDto dto)
        {
            var user = CurrentUserWithCart();
            if (user == null) return NoProfile();
            if (!user.Cart.Any(a => a.Status == ArtworkStatus.ForSale))
            {
                return ApiProblem(StatusCodes.Status400BadRequest, "The cart is empty (or nothing in it is for sale any more).");
            }

            var order = _userService.Checkout(user.Id, dto.ToModel());
            return CreatedAtAction(nameof(OrdersApiController.Get), "OrdersApi", new { id = order.Id }, OrderDto.From(order));
        }

        // ---------- Favourites ----------

        [HttpGet("favorites")]
        public ActionResult<List<ArtworkDto>> GetFavorites()
        {
            var user = _userService.GetByEmail(CurrentEmail);
            if (user == null) return NoProfile();

            return _userService.GetWithFavorites(user.Id).FavoriteArtworks.Select(ArtworkDto.From).ToList();
        }

        [HttpPost("favorites/{artworkId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult AddFavorite(Guid artworkId)
        {
            if (_artworkService.GetById(artworkId) == null) return NotFound();

            _userService.FavoriteArtwork(CurrentEmail, artworkId);
            return NoContent();
        }

        [HttpDelete("favorites/{artworkId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult RemoveFavorite(Guid artworkId)
        {
            var user = _userService.GetWithRelationsByEmail(CurrentEmail);
            if (user == null) return NoProfile();
            if (user.FavoriteArtworks.All(a => a.Id != artworkId)) return NotFound();

            _userService.UnfavoriteArtwork(CurrentEmail, artworkId);
            return NoContent();
        }

        // ---------- Followed artists ----------

        [HttpGet("following")]
        public ActionResult<List<ArtistSummaryDto>> GetFollowing()
        {
            var user = _userService.GetWithRelationsByEmail(CurrentEmail);
            if (user == null) return NoProfile();

            return user.FollowedArtists.Select(ArtistSummaryDto.From).ToList();
        }

        [HttpPost("following/{artistId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Follow(Guid artistId)
        {
            if (_artistService.GetById(artistId) == null) return NotFound();

            _artistService.Follow(CurrentEmail, artistId);
            return NoContent();
        }

        [HttpDelete("following/{artistId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Unfollow(Guid artistId)
        {
            var user = _userService.GetWithRelationsByEmail(CurrentEmail);
            if (user == null) return NoProfile();
            if (user.FollowedArtists.All(a => a.Id != artistId)) return NotFound();

            _artistService.Unfollow(CurrentEmail, artistId);
            return NoContent();
        }

        private User CurrentUserWithCart()
        {
            var user = _userService.GetByEmail(CurrentEmail);
            return user == null ? null : _userService.GetWithCart(user.Id);
        }

        private ObjectResult NoProfile() =>
            ApiProblem(StatusCodes.Status404NotFound, "There is no user profile for this account.");
    }
}
