using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class EventService : IEventService
    {
        private readonly IRepository<Event> _eventRepository;
        private readonly IRepository<Artist> _artistRepository;

        public EventService(IRepository<Event> eventRepository, IRepository<Artist> artistRepository)
        {
            _eventRepository = eventRepository;
            _artistRepository = artistRepository;
        }

        // The lists are sorted here instead of in SQL, and without joining the artist (the pages show the
        // stored ArtistName). Under load, sorting in SQL needed a memory grant per request and the requests
        // queued for memory for up to 25 s (RESOURCE_SEMAPHORE, found with JMeter); a plain read needs none.
        public List<Event> GetAllOrderedByStartTime()
        {
            return _eventRepository.GetAll()
                .OrderBy(e => e.StartTime)
                .ToList();
        }

        public List<Event> GetPendingOrderedByStartTime()
        {
            return _eventRepository.GetAll(predicate: e => e.Status == EventStatus.Pending)
                .OrderBy(e => e.StartTime)
                .ToList();
        }

        public Event GetById(Guid id)
        {
            return _eventRepository.GetById(id);
        }

        public Event GetDetails(Guid id)
        {
            var ev = _eventRepository.Get(e => e.Id == id, q => q.Include(e => e.Artist));
            if (ev != null)
                RejectExpiredPendingEvents(new[] { ev });

            return ev;
        }

        public Event Create(Event @event, string artistEmail)
        {
            var artist = _artistRepository.Get(a => a.Email == artistEmail);
            if (artist == null) return null;

            @event.Id = Guid.Empty;
            @event.ArtistId = artist.Id;
            @event.ArtistName = $"{artist.Name} {artist.Surname}";
            @event.Status = EventStatus.Pending;
            @event.Comment = null;
            @event.EndTime = @event.StartTime + @event.Duration;

            return _eventRepository.Insert(@event);
        }

        public Event Update(Event @event)
        {
            var existing = _eventRepository.GetById(@event.Id);
            if (existing == null) return null;

            existing.Name = @event.Name;
            existing.Description = @event.Description;
            existing.StartTime = @event.StartTime;
            existing.Duration = @event.Duration;
            existing.EndTime = @event.StartTime + @event.Duration;
            existing.ImageURL = @event.ImageURL;
            existing.TicketPrice = @event.TicketPrice;

            return _eventRepository.Update(existing);
        }

        public void Delete(Guid id)
        {
            var ev = _eventRepository.GetById(id);
            if (ev != null)
                _eventRepository.Delete(ev);
        }

        public bool Approve(Guid id)
        {
            var ev = _eventRepository.GetById(id);
            if (ev == null) return false;

            ev.Status = EventStatus.Approved;
            _eventRepository.Update(ev);
            return true;
        }

        public bool Reject(Guid id, string comment)
        {
            var ev = _eventRepository.GetById(id);
            if (ev == null) return false;

            ev.Status = EventStatus.Rejected;
            ev.Comment = comment;
            _eventRepository.Update(ev);
            return true;
        }

        public void RejectExpiredPendingEvents(IEnumerable<Event> events)
        {
            if (events == null) return;

            var changed = false;
            foreach (var ev in events)
            {
                if (ev.Status == EventStatus.Pending && ev.StartTime <= DateTime.Now)
                {
                    ev.Status = EventStatus.Rejected;
                    ev.Comment = Constants.ExpiredEventComment;
                    changed = true;
                }
            }

            if (changed)
                _eventRepository.SaveChanges();
        }
    }
}
