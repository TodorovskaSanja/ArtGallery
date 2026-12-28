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
    public class TicketsApiControllerTests
    {
        private readonly Mock<ITicketService> _ticketService = new();
        private readonly Mock<IEventService> _eventService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly TicketsApiController _controller;
        private readonly User _user = TestData.User("user@gmail.com");

        public TicketsApiControllerTests()
        {
            _controller = new TicketsApiController(_ticketService.Object, _eventService.Object, _userService.Object);
            _userService.Setup(s => s.GetByEmail(_user.Email)).Returns(_user);
            Setup(_controller, UserWith(_user.Email, "User"));
        }

        [Fact]
        public void Buy_ApprovedUpcomingEvent_Returns201()
        {
            var ev = TestData.Event(status: EventStatus.Approved, ticketPrice: 5);
            _eventService.Setup(s => s.GetById(ev.Id)).Returns(ev);
            _ticketService.Setup(s => s.Create(It.IsAny<Ticket>()))
                .Returns((Ticket t) => { t.Id = Guid.NewGuid(); t.Price = 15; return t; });
            _ticketService.Setup(s => s.GetDetails(It.IsAny<Guid>()))
                .Returns((Guid id) => new Ticket { Id = id, Event = ev, EventId = ev.Id, User = _user, UserId = _user.Id, NumTickets = 3, Price = 15 });

            var result = _controller.Buy(new BuyTicketDto { EventId = ev.Id, NumTickets = 3 });

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal(15, Assert.IsType<TicketDto>(created.Value).Price);
            _ticketService.Verify(s => s.Create(It.Is<Ticket>(t => t.EventId == ev.Id && t.UserId == _user.Id && t.NumTickets == 3)), Times.Once);
        }

        [Theory]
        [InlineData(EventStatus.Pending)]
        [InlineData(EventStatus.Rejected)]
        public void Buy_EventNotApproved_Returns409(EventStatus status)
        {
            var ev = TestData.Event(status: status);
            _eventService.Setup(s => s.GetById(ev.Id)).Returns(ev);

            var result = _controller.Buy(new BuyTicketDto { EventId = ev.Id, NumTickets = 1 });

            Assert.Equal(409, StatusOf(result));
            _ticketService.Verify(s => s.Create(It.IsAny<Ticket>()), Times.Never);
        }

        [Fact]
        public void Buy_EventAlreadyStarted_Returns409()
        {
            var ev = TestData.Event(status: EventStatus.Approved, startTime: DateTime.Now.AddMinutes(-5));
            _eventService.Setup(s => s.GetById(ev.Id)).Returns(ev);

            Assert.Equal(409, StatusOf(_controller.Buy(new BuyTicketDto { EventId = ev.Id, NumTickets = 1 })));
        }

        [Fact]
        public void Buy_UnknownEvent_Returns404()
        {
            Assert.Equal(404, StatusOf(_controller.Buy(new BuyTicketDto { EventId = Guid.NewGuid(), NumTickets = 1 })));
        }

        [Fact]
        public void Get_SomeoneElsesTicket_Returns403()
        {
            var ticket = TestData.Ticket(TestData.Event(), TestData.User("other@gmail.com"));
            _ticketService.Setup(s => s.GetDetails(ticket.Id)).Returns(ticket);

            Assert.IsType<ForbidResult>(_controller.Get(ticket.Id).Result);
        }

        [Fact]
        public void Get_OwnTicket_ReturnsDto()
        {
            var ticket = TestData.Ticket(TestData.Event(), _user, 2);
            _ticketService.Setup(s => s.GetDetails(ticket.Id)).Returns(ticket);

            Assert.Equal(2, _controller.Get(ticket.Id).Value.NumTickets);
        }

        [Fact]
        public void GetAll_User_GetsOnlyOwnTickets()
        {
            _ticketService.Setup(s => s.GetAll(_user.Id)).Returns(new List<Ticket> { TestData.Ticket(TestData.Event(), _user) });

            var result = _controller.GetAll();

            Assert.Single(result.Value);
            _ticketService.Verify(s => s.GetAll(_user.Id), Times.Once);
        }

        [Fact]
        public void Delete_OwnTicket_Returns204()
        {
            var ticket = TestData.Ticket(TestData.Event(), _user);
            _ticketService.Setup(s => s.GetDetails(ticket.Id)).Returns(ticket);

            Assert.IsType<NoContentResult>(_controller.Delete(ticket.Id));
            _ticketService.Verify(s => s.Delete(ticket.Id), Times.Once);
        }
    }
}
