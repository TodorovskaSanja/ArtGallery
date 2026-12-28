using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class EventServiceTests
    {
        private readonly List<Event> _events = new();
        private readonly List<Artist> _artists = new();
        private readonly Mock<IRepository<Event>> _eventRepo;
        private readonly EventService _service;

        public EventServiceTests()
        {
            _eventRepo = RepositoryMock.Create(_events);
            _service = new EventService(_eventRepo.Object, RepositoryMock.Create(_artists).Object);
        }

        [Fact]
        public void Create_SetsPendingArtistAndEndTime()
        {
            var artist = TestData.Artist(name: "Jane", surname: "Doe");
            _artists.Add(artist);
            var start = new DateTime(2030, 5, 1, 18, 0, 0);

            var created = _service.Create(new Event
            {
                Name = "Opening",
                StartTime = start,
                Duration = TimeSpan.FromHours(3),
                Status = EventStatus.Approved,
                Comment = "should be cleared"
            }, artist.Email);

            Assert.Equal(EventStatus.Pending, created.Status);
            Assert.Null(created.Comment);
            Assert.Equal(artist.Id, created.ArtistId);
            Assert.Equal("Jane Doe", created.ArtistName);
            Assert.Equal(new DateTime(2030, 5, 1, 21, 0, 0), created.EndTime);
        }

        [Fact]
        public void Create_UnknownArtist_ReturnsNull()
        {
            Assert.Null(_service.Create(new Event { Name = "X" }, "unknown@gmail.com"));
            _eventRepo.Verify(r => r.Insert(It.IsAny<Event>()), Times.Never);
        }

        [Fact]
        public void Update_RecalculatesEndTime_AndKeepsStatusAndComment()
        {
            var existing = TestData.Event(status: EventStatus.Rejected);
            existing.Comment = "Not this time";
            _events.Add(existing);
            var newStart = new DateTime(2030, 6, 1, 10, 0, 0);

            _service.Update(new Event
            {
                Id = existing.Id,
                Name = "Renamed",
                StartTime = newStart,
                Duration = TimeSpan.FromHours(4),
                TicketPrice = 12,
                Status = EventStatus.Approved,
                Comment = "Another one"
            });

            Assert.Equal("Renamed", existing.Name);
            Assert.Equal(newStart, existing.StartTime);
            Assert.Equal(newStart.AddHours(4), existing.EndTime);
            Assert.Equal(12, existing.TicketPrice);
            Assert.Equal(EventStatus.Rejected, existing.Status);
            Assert.Equal("Not this time", existing.Comment);
        }

        [Fact]
        public void Approve_SetsApproved()
        {
            var ev = TestData.Event(status: EventStatus.Pending);
            _events.Add(ev);

            Assert.True(_service.Approve(ev.Id));
            Assert.Equal(EventStatus.Approved, ev.Status);
            // added after mutation testing: without this, removing "_eventRepository.Update(ev)" went unnoticed
            _eventRepo.Verify(r => r.Update(ev), Times.Once);
        }

        [Fact]
        public void Reject_SetsRejectedWithComment()
        {
            var ev = TestData.Event(status: EventStatus.Pending);
            _events.Add(ev);

            Assert.True(_service.Reject(ev.Id, "Fully booked"));
            Assert.Equal(EventStatus.Rejected, ev.Status);
            Assert.Equal("Fully booked", ev.Comment);
            // added after mutation testing: the change must also be saved.
            _eventRepo.Verify(r => r.Update(ev), Times.Once);
        }

        [Fact]
        public void ApproveAndReject_UnknownEvent_ReturnFalse()
        {
            Assert.False(_service.Approve(Guid.NewGuid()));
            Assert.False(_service.Reject(Guid.NewGuid(), "x"));
        }

        [Fact]
        public void RejectExpiredPendingEvents_RejectsPendingEventsInThePast()
        {
            var past = TestData.Event(status: EventStatus.Pending, startTime: DateTime.Now.AddDays(-1));

            _service.RejectExpiredPendingEvents(new[] { past });

            Assert.Equal(EventStatus.Rejected, past.Status);
            Assert.Equal(Constants.ExpiredEventComment, past.Comment);
            _eventRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void RejectExpiredPendingEvents_LeavesFutureAndNonPendingEventsAlone()
        {
            var futurePending = TestData.Event(status: EventStatus.Pending, startTime: DateTime.Now.AddDays(1));
            var pastApproved = TestData.Event(status: EventStatus.Approved, startTime: DateTime.Now.AddDays(-1));

            _service.RejectExpiredPendingEvents(new[] { futurePending, pastApproved });

            Assert.Equal(EventStatus.Pending, futurePending.Status);
            Assert.Equal(EventStatus.Approved, pastApproved.Status);
            _eventRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void RejectExpiredPendingEvents_Null_DoesNotThrow()
        {
            var exception = Record.Exception(() => _service.RejectExpiredPendingEvents(null));

            Assert.Null(exception);
        }

        [Fact]
        public void GetDetails_RejectsExpiredPendingEvent()
        {
            var past = TestData.Event(status: EventStatus.Pending, startTime: DateTime.Now.AddHours(-2));
            _events.Add(past);

            var result = _service.GetDetails(past.Id);

            Assert.Equal(EventStatus.Rejected, result.Status);
        }

        [Fact]
        public void GetAllOrderedByStartTime_SortsByStartTime()
        {
            var later = TestData.Event(startTime: DateTime.Now.AddDays(10));
            var sooner = TestData.Event(startTime: DateTime.Now.AddDays(1));
            _events.AddRange(new[] { later, sooner });

            var result = _service.GetAllOrderedByStartTime();

            Assert.Equal(new[] { sooner, later }, result);
        }

        [Fact]
        public void GetPendingOrderedByStartTime_ReturnsOnlyPending()
        {
            _events.Add(TestData.Event(status: EventStatus.Approved));
            _events.Add(TestData.Event(status: EventStatus.Rejected));
            var pending = TestData.Event(status: EventStatus.Pending);
            _events.Add(pending);

            var result = _service.GetPendingOrderedByStartTime();

            Assert.Same(pending, Assert.Single(result));
        }

        [Fact]
        public void Delete_RemovesEvent()
        {
            var ev = TestData.Event();
            _events.Add(ev);

            _service.Delete(ev.Id);

            Assert.Empty(_events);
        }

        // added after mutation testing

        [Fact]
        public void GetPendingOrderedByStartTime_SortsByStartTime()
        {
            var later = TestData.Event(status: EventStatus.Pending, startTime: DateTime.Now.AddDays(10));
            var sooner = TestData.Event(status: EventStatus.Pending, startTime: DateTime.Now.AddDays(1));
            _events.AddRange(new[] { later, sooner });

            Assert.Equal(new[] { sooner, later }, _service.GetPendingOrderedByStartTime());
        }

        [Fact]
        public void GetById_ReturnsTheRightEvent()
        {
            var first = TestData.Event();
            var second = TestData.Event();
            _events.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
        }
    }
}
