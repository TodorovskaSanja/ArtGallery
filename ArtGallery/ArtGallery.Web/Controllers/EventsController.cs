using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers
{
    public class EventsController : Controller
    {
        private readonly IEventService _eventService;
        private readonly IArtistService _artistService;

        public EventsController(IEventService eventService, IArtistService artistService)
        {
            _eventService = eventService;
            _artistService = artistService;
        }

        // GET: Events
        public IActionResult Index()
        {
            return View(_eventService.GetAllOrderedByStartTime());
        }

        // GET: Events/Details/5
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ev = _eventService.GetDetails(id.Value);
            if (ev == null)
            {
                return NotFound();
            }

            return View(ev);
        }

        // GET: Events/Create
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Create()
        {
            var artist = _artistService.GetByEmail(User.Identity?.Name);
            if (artist == null)
            {
                return NotFound();
            }

            return View(new Event
            {
                ArtistId = artist.Id,
                Status = EventStatus.Pending,
                StartTime = DateTime.Today.AddDays(1).AddHours(18),
                Duration = TimeSpan.FromHours(2)
            });
        }

        // POST: Events/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Create([Bind(EditableFields)] Event @event, int durationHours)
        {
            ApplyDuration(@event, durationHours);

            if (ModelState.IsValid)
            {
                var created = _eventService.Create(@event, User.Identity?.Name);
                if (created != null)
                {
                    TempData["alertMessage"] = "Your event has been successfully sent for review. You can view its status on your profile.";
                    return RedirectToAction(nameof(Details), new { id = created.Id });
                }
            }

            return View(@event);
        }

        // GET: Events/Edit/5
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ev = _eventService.GetById(id.Value);
            if (ev == null)
            {
                return NotFound();
            }

            return View(ev);
        }

        // POST: Events/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit([Bind(EditableFields)] Event @event, int durationHours)
        {
            ApplyDuration(@event, durationHours);

            if (!ModelState.IsValid)
            {
                return View(@event);
            }

            var updated = _eventService.Update(@event);
            if (updated == null)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id = @event.Id });
        }

        // GET: Events/Delete/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var ev = _eventService.GetById(id.Value);
            if (ev == null)
            {
                return NotFound();
            }
            return View(ev);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public IActionResult DeleteConfirmed(Guid id)
        {
            _eventService.Delete(id);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult ApproveEvent(Guid id)
        {
            return _eventService.Approve(id)
                ? RedirectToAction(nameof(Details), new { id })
                : RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult RejectEvent(Guid id, string comment)
        {
            return _eventService.Reject(id, comment)
                ? RedirectToAction(nameof(Details), new { id })
                : RedirectToAction(nameof(Index));
        }

        // Fields the create / edit forms may set. EndTime is calculated in the service,
        // Status / Comment / ArtistName are set by the service and admin actions only.
        private const string EditableFields = "Id,Name,Description,StartTime,ImageURL,ArtistId,TicketPrice";

        // The form asks for the duration in whole hours (1-12, as before).
        private void ApplyDuration(Event @event, int durationHours)
        {
            if (durationHours < 1 || durationHours > 12)
            {
                ModelState.AddModelError(nameof(Event.Duration), "The duration must be between 1 and 12 hours.");
            }

            @event.Duration = TimeSpan.FromHours(Math.Clamp(durationHours, 1, 12));
        }
    }
}
