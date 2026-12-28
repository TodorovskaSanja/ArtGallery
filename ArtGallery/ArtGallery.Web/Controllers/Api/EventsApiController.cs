using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    [Route("api/events")]
    public class EventsApiController : ApiControllerBase
    {
        private readonly IEventService _eventService;
        private readonly IArtistService _artistService;

        public EventsApiController(IEventService eventService, IArtistService artistService)
        {
            _eventService = eventService;
            _artistService = artistService;
        }

        // Events ordered by start time. Everyone sees approved events; artists also see their own,
        // admins see all. Optional filter: /api/events?status=Approved
        [HttpGet]
        [AllowAnonymous]
        public ActionResult<List<EventDto>> GetAll(EventStatus? status)
        {
            var events = _eventService.GetAllOrderedByStartTime();
            _eventService.RejectExpiredPendingEvents(events);

            return events
                .Where(CanView)
                .Where(e => status == null || e.Status == status)
                .Select(EventDto.From)
                .ToList();
        }

        // Events waiting for approval (admins only).
        [HttpGet("pending")]
        [Authorize(Roles = AdminRole)]
        public ActionResult<List<EventDto>> GetPending()
        {
            var pending = _eventService.GetPendingOrderedByStartTime();
            _eventService.RejectExpiredPendingEvents(pending);

            return pending
                .Where(e => e.Status == EventStatus.Pending)
                .Select(EventDto.From)
                .ToList();
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<EventDto> Get(Guid id)
        {
            var ev = _eventService.GetDetails(id);
            if (ev == null || !CanView(ev)) return NotFound();

            return EventDto.From(ev);
        }

        // Creates an event for the calling artist. It starts as Pending until an admin approves it.
        [HttpPost]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<EventDto> Create(SaveEventDto dto)
        {
            ValidateStartTime(dto);
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var created = _eventService.Create(dto.ToModel(), CurrentEmail);
            if (created == null)
            {
                return ApiProblem(StatusCodes.Status400BadRequest, "There is no artist profile for this account.");
            }

            return CreatedAtAction(nameof(Get), new { id = created.Id }, EventDto.From(created));
        }

        // Updates one of the calling artist's events (only before it starts).
        [HttpPut("{id:guid}")]
        [Authorize(Roles = ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Update(Guid id, SaveEventDto dto)
        {
            var existing = _eventService.GetDetails(id);
            if (existing == null) return NotFound();
            if (!IsOwnEvent(existing)) return ForbidApi();
            if (existing.StartTime <= DateTime.Now)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "An event can't be changed after it has started.");
            }

            ValidateStartTime(dto);
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            _eventService.Update(dto.ToModel(id));
            return NoContent();
        }

        // Deletes an event (its artist or an admin). Its tickets are deleted too.
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = AdminRole + "," + ArtistRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(Guid id)
        {
            var existing = _eventService.GetDetails(id);
            if (existing == null) return NotFound();
            if (!IsAdmin && !IsOwnEvent(existing)) return ForbidApi();

            _eventService.Delete(id);
            return NoContent();
        }

        [HttpPost("{id:guid}/approve")]
        [Authorize(Roles = AdminRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Approve(Guid id)
        {
            var existing = _eventService.GetDetails(id);
            if (existing == null) return NotFound();
            if (existing.Status != EventStatus.Pending)
            {
                return ApiProblem(StatusCodes.Status409Conflict, $"Only pending events can be approved (this one is {existing.Status}).");
            }

            _eventService.Approve(id);
            return NoContent();
        }

        [HttpPost("{id:guid}/reject")]
        [Authorize(Roles = AdminRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Reject(Guid id, RejectEventDto dto)
        {
            var existing = _eventService.GetDetails(id);
            if (existing == null) return NotFound();
            if (existing.Status != EventStatus.Pending)
            {
                return ApiProblem(StatusCodes.Status409Conflict, $"Only pending events can be rejected (this one is {existing.Status}).");
            }

            _eventService.Reject(id, dto.Comment);
            return NoContent();
        }

        private bool CanView(Event ev) =>
            ev.Status == EventStatus.Approved || IsAdmin || IsOwnEvent(ev);

        private bool IsOwnEvent(Event ev)
        {
            if (CurrentEmail == null || ev.ArtistId == null) return false;
            if (ev.Artist != null) return IsCurrentEmail(ev.Artist.Email);

            var artist = _artistService.GetByEmail(CurrentEmail);
            return artist != null && ev.ArtistId == artist.Id;
        }

        private void ValidateStartTime(SaveEventDto dto)
        {
            if (dto.StartTime.HasValue && dto.StartTime.Value <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(SaveEventDto.StartTime), "The event must start in the future.");
            }
        }
    }
}
