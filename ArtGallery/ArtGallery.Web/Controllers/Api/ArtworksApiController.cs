using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    [Route("api/artworks")]
    public class ArtworksApiController : ApiControllerBase
    {
        private readonly IArtworkService _artworkService;
        private readonly IArtistService _artistService;

        public ArtworksApiController(IArtworkService artworkService, IArtistService artistService)
        {
            _artworkService = artworkService;
            _artistService = artistService;
        }

        // All artworks, optionally filtered, e.g. /api/artworks?category=Painting&status=ForSale&search=sun
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<List<ArtworkDto>> GetAll(ArtworkCategory? category, ArtworkStatus? status, string search)
        {
            return _artworkService
                .Filter(category?.ToString(), status?.ToString(), search)
                .Select(ArtworkDto.From)
                .ToList();
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<ArtworkDto> Get(Guid id)
        {
            var artwork = _artworkService.GetDetails(id);
            if (artwork == null) return NotFound();

            return ArtworkDto.From(artwork);
        }

        // Creates an artwork for the calling artist.
        [HttpPost]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<ArtworkDto> Create(SaveArtworkDto dto)
        {
            ValidateSaleFields(dto.Status, dto.Price);
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var created = _artworkService.Create(dto.ToModel(), CurrentEmail);
            if (created == null)
            {
                return ApiProblem(StatusCodes.Status400BadRequest, "There is no artist profile for this account.");
            }

            return CreatedAtAction(nameof(Get), new { id = created.Id }, ArtworkDto.From(created));
        }

        // Updates one of the calling artist's artworks (not possible once it is purchased).
        [HttpPut("{id:guid}")]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Update(Guid id, SaveArtworkDto dto)
        {
            var existing = _artworkService.GetById(id);
            if (existing == null) return NotFound();
            if (!IsOwnArtwork(existing)) return ForbidApi();
            if (existing.Status == ArtworkStatus.Purchased)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "A purchased artwork can't be changed.");
            }

            ValidateSaleFields(dto.Status, dto.Price);
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            _artworkService.Update(dto.ToModel(id));
            return NoContent();
        }

        // Deletes an artwork (its artist or an admin).
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = AdminRole + "," + ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(Guid id)
        {
            var existing = _artworkService.GetById(id);
            if (existing == null) return NotFound();
            if (!IsAdmin && !IsOwnArtwork(existing)) return ForbidApi();

            _artworkService.Delete(id);
            return NoContent();
        }

        // Puts one of the calling artist's artworks up for sale.
        [HttpPost("{id:guid}/sell")]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Sell(Guid id, SellArtworkDto dto)
        {
            var existing = _artworkService.GetById(id);
            if (existing == null) return NotFound();
            if (!IsOwnArtwork(existing)) return ForbidApi();
            if (existing.Status == ArtworkStatus.Purchased)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "This artwork has already been purchased.");
            }

            _artworkService.Sell(id, dto.Price);
            return NoContent();
        }

        private bool IsOwnArtwork(Artwork artwork)
        {
            var artist = _artistService.GetByEmail(CurrentEmail);
            return artist != null && artwork.ArtistId == artist.Id;
        }

        private void ValidateSaleFields(ArtworkStatus status, int price)
        {
            if (status == ArtworkStatus.Purchased)
            {
                ModelState.AddModelError(nameof(SaveArtworkDto.Status), "Status must be NotForSale or ForSale.");
            }
            if (status == ArtworkStatus.ForSale && price <= 0)
            {
                ModelState.AddModelError(nameof(SaveArtworkDto.Price), "An artwork for sale needs a price greater than 0.");
            }
        }
    }
}
