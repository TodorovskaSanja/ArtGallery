using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArtGallery.Web.Controllers
{
    public class TicketsController : Controller
    {
        private readonly ITicketService _ticketService;
        private readonly IEventService _eventService;
        private readonly IUserService _userService;

        public TicketsController(ITicketService ticketService, IEventService eventService, IUserService userService)
        {
            _ticketService = ticketService;
            _eventService = eventService;
            _userService = userService;
        }

        // GET: Tickets  (admin: all tickets, or one user's with /Tickets/Index/5; user: only their own)
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Index(Guid? id)
        {
            id = User.ResolveListOwner(_userService, id, out var allowed);
            if (!allowed)
            {
                return NotFound();
            }

            var tickets = _ticketService.GetAll(id);

            if (id.HasValue)
            {
                ViewBag.usrId = id;
            }

            return View(tickets);
        }

        // GET: Tickets/Details/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ticket = _ticketService.GetDetails(id.Value);
            if (ticket == null || !User.CanAccessUser(_userService, ticket.UserId))
            {
                return NotFound();
            }

            return View(ticket);
        }

        // GET: Tickets/Create/5  (5 = event id)
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Create(Guid id)
        {
            var ev = _eventService.GetById(id);
            if (ev == null)
            {
                return NotFound();
            }

            var user = _userService.GetByEmail(User.Identity?.Name);
            if (user == null)
            {
                return NotFound();
            }

            var model = new Ticket
            {
                EventId = ev.Id,
                Event = ev,
                NumTickets = 1,
                Price = ev.TicketPrice,
                UserId = user.Id,
                User = user
            };

            return View(model);
        }

        // POST: Tickets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Create([Bind("Id,EventId,UserId,NumTickets,Price,WhenBought")] Ticket ticket)
        {
            if (ModelState.IsValid)
            {
                var created = _ticketService.Create(ticket);

                TempData["alertMessage"] = "Your tickets have been successfully reserved.";
                return RedirectToAction(nameof(Details), new { id = created.Id });
            }

            // The view needs the event and user to render again.
            if (ticket.EventId.HasValue)
                ticket.Event = _eventService.GetById(ticket.EventId.Value);
            if (ticket.UserId.HasValue)
                ticket.User = _userService.GetById(ticket.UserId.Value);

            return View(ticket);
        }

        // GET: Tickets/Edit/5
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ticket = _ticketService.GetById(id.Value);
            if (ticket == null)
            {
                return NotFound();
            }

            PopulateEditLists(ticket);
            return View(ticket);
        }

        // POST: Tickets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Edit([Bind("Id,EventId,UserId,NumTickets,Price,WhenBought")] Ticket ticket)
        {
            if (ModelState.IsValid)
            {
                var updated = _ticketService.Update(ticket);
                if (updated == null)
                {
                    return NotFound();
                }
                return RedirectToAction(nameof(Details), new { id = ticket.Id });
            }

            PopulateEditLists(ticket);
            return View(ticket);
        }

        // GET: Tickets/Delete/5  (cancel a ticket: its owner or an admin)
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ticket = _ticketService.GetById(id.Value);
            if (ticket == null || !User.CanAccessUser(_userService, ticket.UserId))
            {
                return NotFound();
            }
            return View(ticket);
        }

        // POST: Tickets/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult DeleteConfirmed(Guid id)
        {
            var ticket = _ticketService.GetById(id);
            if (ticket == null || !User.CanAccessUser(_userService, ticket.UserId))
            {
                return NotFound();
            }

            _ticketService.Delete(id);

            if (User.IsInRole(nameof(Role.User)))
            {
                return RedirectToAction(nameof(Index), new { id = ticket.UserId });
            }
            return RedirectToAction(nameof(Index));
        }

        private void PopulateEditLists(Ticket ticket)
        {
            ViewBag.EventId = new SelectList(_eventService.GetAllOrderedByStartTime(), "Id", "Name", ticket.EventId);
            ViewBag.UserId = new SelectList(_userService.GetAll(), "Id", "Name", ticket.UserId);
        }
    }
}
