using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    public interface IEventService
    {
        List<Event> GetAllOrderedByStartTime();
        List<Event> GetPendingOrderedByStartTime();
        Event GetById(Guid id);

        // Gets an event with its artist and rejects it if it is still pending after its start time.
        Event GetDetails(Guid id);

        // Creates a pending event for the artist with the given email (EndTime = StartTime + Duration). Returns null if no such artist.
        Event Create(Event @event, string artistEmail);
        Event Update(Event @event);
        void Delete(Guid id);

        bool Approve(Guid id);
        bool Reject(Guid id, string comment);

        // Rejects every event in the list that is still pending after its start time.
        void RejectExpiredPendingEvents(IEnumerable<Event> events);
    }
}
