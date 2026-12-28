using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;

namespace ArtGallery.UnitTests.Web.Api
{
    public class EventsApiControllerTests
    {
        private readonly Mock<IEventService> _eventService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly EventsApiController _controller;
        private readonly Artist _artist = TestData.Artist("artist@test.local");

        public EventsApiControllerTests()
        {
            _controller = new EventsApiController(_eventService.Object, _artistService.Object);
            _artistService.Setup(s => s.GetByEmail(_artist.Email)).Returns(_artist);
        }

        private static SaveEventDto ValidDto(DateTime? start = null) => new()
        {
            Name = "Opening",
            Description = "New works",
            StartTime = start ?? DateTime.Now.AddDays(5),
            DurationHours = 3,
            TicketPrice = 5
        };

        [Fact]
        public void GetAll_Anonymous_SeesOnlyApprovedEvents()
        {
            Setup(_controller);
            _eventService.Setup(s => s.GetAllOrderedByStartTime()).Returns(new List<Event>
            {
                TestData.Event(_artist, EventStatus.Approved),
                TestData.Event(_artist, EventStatus.Pending),
                TestData.Event(_artist, EventStatus.Rejected)
            });

            var result = _controller.GetAll(null);

            Assert.Equal(EventStatus.Approved, Assert.Single(result.Value).Status);
        }

        [Fact]
        public void GetAll_Admin_SeesEverything()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            _eventService.Setup(s => s.GetAllOrderedByStartTime()).Returns(new List<Event>
            {
                TestData.Event(_artist, EventStatus.Approved),
                TestData.Event(_artist, EventStatus.Pending)
            });

            Assert.Equal(2, _controller.GetAll(null).Value.Count);
        }

        [Fact]
        public void GetAll_FiltersByStatus()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            _eventService.Setup(s => s.GetAllOrderedByStartTime()).Returns(new List<Event>
            {
                TestData.Event(_artist, EventStatus.Approved),
                TestData.Event(_artist, EventStatus.Pending)
            });

            var result = _controller.GetAll(EventStatus.Pending);

            Assert.Equal(EventStatus.Pending, Assert.Single(result.Value).Status);
        }

        [Fact]
        public void Get_PendingEvent_IsHiddenFromAnonymous()
        {
            Setup(_controller);
            var ev = TestData.Event(_artist, EventStatus.Pending);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.IsType<NotFoundResult>(_controller.Get(ev.Id).Result);
        }

        [Fact]
        public void Get_PendingEvent_IsVisibleToItsArtist()
        {
            Setup(_controller, UserWith(_artist.Email, "Artist"));
            var ev = TestData.Event(_artist, EventStatus.Pending);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.Equal(ev.Id, _controller.Get(ev.Id).Value.Id);
        }

        [Fact]
        public void Create_Valid_Returns201()
        {
            Setup(_controller, UserWith(_artist.Email, "Artist"));
            _eventService.Setup(s => s.Create(It.IsAny<Event>(), _artist.Email))
                .Returns((Event e, string email) => { e.Id = Guid.NewGuid(); e.Status = EventStatus.Pending; return e; });

            var result = _controller.Create(ValidDto());

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            var dto = Assert.IsType<EventDto>(created.Value);
            Assert.Equal(EventStatus.Pending, dto.Status);
            Assert.Equal(3.0, dto.DurationHours);
        }

        [Fact]
        public void Create_InThePast_Returns400()
        {
            Setup(_controller, UserWith(_artist.Email, "Artist"));

            var result = _controller.Create(ValidDto(DateTime.Now.AddDays(-1)));

            Assert.Equal(400, StatusOf(result));
            _eventService.Verify(s => s.Create(It.IsAny<Event>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Update_SomeoneElsesEvent_Returns403()
        {
            Setup(_controller, UserWith(_artist.Email, "Artist"));
            var ev = TestData.Event(TestData.Artist("other@gmail.com"), EventStatus.Approved);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.IsType<ForbidResult>(_controller.Update(ev.Id, ValidDto()));
        }

        [Fact]
        public void Update_EventThatAlreadyStarted_Returns409()
        {
            Setup(_controller, UserWith(_artist.Email, "Artist"));
            var ev = TestData.Event(_artist, EventStatus.Approved, DateTime.Now.AddHours(-1));
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.Equal(409, StatusOf(_controller.Update(ev.Id, ValidDto())));
        }

        [Fact]
        public void Approve_PendingEvent_Returns204()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var ev = TestData.Event(_artist, EventStatus.Pending);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.IsType<NoContentResult>(_controller.Approve(ev.Id));
            _eventService.Verify(s => s.Approve(ev.Id), Times.Once);
        }

        [Theory]
        [InlineData(EventStatus.Approved)]
        [InlineData(EventStatus.Rejected)]
        public void Approve_NonPendingEvent_Returns409(EventStatus status)
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var ev = TestData.Event(_artist, status);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            Assert.Equal(409, StatusOf(_controller.Approve(ev.Id)));
            _eventService.Verify(s => s.Approve(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public void Reject_PendingEvent_PassesComment()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var ev = TestData.Event(_artist, EventStatus.Pending);
            _eventService.Setup(s => s.GetDetails(ev.Id)).Returns(ev);

            var result = _controller.Reject(ev.Id, new RejectEventDto { Comment = "Fully booked" });

            Assert.IsType<NoContentResult>(result);
            _eventService.Verify(s => s.Reject(ev.Id, "Fully booked"), Times.Once);
        }

        [Fact]
        public void Delete_Missing_Returns404()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));

            Assert.IsType<NotFoundResult>(_controller.Delete(Guid.NewGuid()));
        }
    }
}
