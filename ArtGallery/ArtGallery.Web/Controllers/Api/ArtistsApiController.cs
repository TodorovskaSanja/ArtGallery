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
    [Route("api/artists")]
    public class ArtistsApiController : ApiControllerBase
    {
        private readonly IArtistService _artistService;
        private readonly IEventService _eventService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ArtistsApiController(IArtistService artistService, IEventService eventService, UserManager<ApplicationUser> userManager)
        {
            _artistService = artistService;
            _eventService = eventService;
            _userManager = userManager;
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult<List<ArtistDto>> GetAll()
        {
            return _artistService.GetAllWithCounts().Select(ArtistDto.From).ToList();
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<ArtistDto> Get(Guid id)
        {
            var artist = _artistService.GetDetails(id);
            if (artist == null) return NotFound();

            return ArtistDto.From(artist);
        }

        [HttpGet("{id:guid}/artworks")]
        [AllowAnonymous]
        public ActionResult<List<ArtworkDto>> GetArtworks(Guid id)
        {
            var artist = _artistService.GetDetails(id);
            if (artist == null) return NotFound();

            return artist.Artworks.OrderBy(a => a.Name).Select(ArtworkDto.From).ToList();
        }

        // The artist's events. Pending / rejected events are only shown to the artist and admins.
        [HttpGet("{id:guid}/events")]
        [AllowAnonymous]
        public ActionResult<List<EventDto>> GetEvents(Guid id)
        {
            var artist = _artistService.GetDetails(id);
            if (artist == null) return NotFound();

            _eventService.RejectExpiredPendingEvents(artist.Events);

            var canSeeAll = IsAdmin || IsCurrentEmail(artist.Email);
            return artist.Events
                .Where(e => canSeeAll || e.Status == EventStatus.Approved)
                .OrderBy(e => e.StartTime)
                .Select(EventDto.From)
                .ToList();
        }

        // Updates the artist's own profile.
        [HttpPut("{id:guid}")]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Update(Guid id, UpdateArtistDto dto)
        {
            var artist = _artistService.GetById(id);
            if (artist == null) return NotFound();
            if (!IsCurrentEmail(artist.Email)) return ForbidApi();

            _artistService.Update(new Artist
            {
                Id = id,
                Name = dto.Name,
                Surname = dto.Surname,
                Biography = dto.Biography,
                ImageURL = dto.ImageURL
            });

            return NoContent();
        }

        // Deletes the artist and their login (the artist themselves or an admin). Artworks and events are kept.
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = AdminRole + "," + ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var artist = _artistService.GetById(id);
            if (artist == null) return NotFound();
            if (!IsAdmin && !IsCurrentEmail(artist.Email)) return ForbidApi();

            var email = artist.Email;
            var identityUser = await _userManager.FindByEmailAsync(email);

            _artistService.DeleteProfile(email);
            if (identityUser != null)
            {
                await _userManager.DeleteAsync(identityUser);
            }

            return NoContent();
        }
    }
}
