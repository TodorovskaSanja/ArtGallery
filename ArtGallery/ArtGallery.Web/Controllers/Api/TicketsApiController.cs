using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    // Event tickets: admins see all of them, users see and buy their own.
    [Route("api/tickets")]
    [Authorize(Roles = AdminRole + "," + UserRole)]
    public class TicketsApiController : ApiControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly IEventService _eventService;
        private readonly IUserService _userService;

        public TicketsApiController(ITicketService ticketService, IEventService eventService, IUserService userService)
        {
            _ticketService = ticketService;
            _eventService = eventService;
            _userService = userService;
        }

        [HttpGet]
        public ActionResult<List<TicketDto>> GetAll()
        {
            Guid? userId = null;
            if (!IsAdmin)
            {
                var user = _userService.GetByEmail(CurrentEmail);
                if (user == null) return new List<TicketDto>();
                userId = user.Id;
            }

            return _ticketService.GetAll(userId)
                .OrderByDescending(t => t.WhenBought)
                .Select(TicketDto.From)
                .ToList();
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<TicketDto> Get(Guid id)
        {
            var ticket = _ticketService.GetDetails(id);
            if (ticket == null) return NotFound();
            if (!IsAdmin && !IsOwnTicket(ticket)) return ForbidApi();

            return TicketDto.From(ticket);
        }

        // Buys tickets for an approved event that hasn't started yet. The price is calculated by the server.
        [HttpPost]
        [Authorize(Roles = UserRole)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public ActionResult<TicketDto> Buy(BuyTicketDto dto)
        {
            var user = _userService.GetByEmail(CurrentEmail);
            if (user == null)
            {
                return ApiProblem(StatusCodes.Status404NotFound, "There is no user profile for this account.");
            }

            var ev = _eventService.GetById(dto.EventId.Value);
            if (ev == null)
            {
                return ApiProblem(StatusCodes.Status404NotFound, "Event not found.");
            }
            if (ev.Status != EventStatus.Approved)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "Tickets can only be bought for approved events.");
            }
            if (ev.StartTime <= DateTime.Now)
            {
                return ApiProblem(StatusCodes.Status409Conflict, "This event has already started.");
            }

            var created = _ticketService.Create(new Ticket
            {
                EventId = ev.Id,
                UserId = user.Id,
                NumTickets = dto.NumTickets
            });

            var details = _ticketService.GetDetails(created.Id);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, TicketDto.From(details));
        }

        // Cancels a ticket (its owner or an admin).
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(Guid id)
        {
            var ticket = _ticketService.GetDetails(id);
            if (ticket == null) return NotFound();
            if (!IsAdmin && !IsOwnTicket(ticket)) return ForbidApi();

            _ticketService.Delete(id);
            return NoContent();
        }

        private bool IsOwnTicket(Ticket ticket) =>
            ticket.User != null && IsCurrentEmail(ticket.User.Email);
    }
}
