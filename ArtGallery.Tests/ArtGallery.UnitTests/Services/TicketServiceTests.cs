using ArtGallery.Domain.Models;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class TicketServiceTests
    {
        private readonly List<Ticket> _tickets = new();
        private readonly List<Event> _events = new();
        private readonly TicketService _service;

        public TicketServiceTests()
        {
            _service = new TicketService(RepositoryMock.Create(_tickets).Object, RepositoryMock.Create(_events).Object);
        }

        [Fact]
        public void Create_CalculatesPriceFromEvent_IgnoringClientPrice()
        {
            var ev = TestData.Event(ticketPrice: 8);
            _events.Add(ev);

            var ticket = _service.Create(new Ticket { EventId = ev.Id, NumTickets = 3, Price = 1 });

            Assert.Equal(24, ticket.Price);
            Assert.True(ticket.WhenBought > DateTime.Now.AddMinutes(-1));
            Assert.Contains(ticket, _tickets);
        }

        [Fact]
        public void Create_FreeEvent_CostsNothing()
        {
            var ev = TestData.Event(ticketPrice: 0);
            _events.Add(ev);

            Assert.Equal(0, _service.Create(new Ticket { EventId = ev.Id, NumTickets = 4 }).Price);
        }

        [Fact]
        public void GetAll_ForUser_ReturnsOnlyTheirTickets()
        {
            var me = TestData.User();
            var other = TestData.User("lucy@gmail.com");
            var ev = TestData.Event();
            _tickets.Add(TestData.Ticket(ev, me));
            _tickets.Add(TestData.Ticket(ev, other));

            var result = _service.GetAll(me.Id);

            Assert.Equal(me.Id, Assert.Single(result).UserId);
            Assert.Equal(2, _service.GetAll().Count);
        }

        [Fact]
        public void Update_CopiesFields()
        {
            var existing = TestData.Ticket(TestData.Event(), TestData.User());
            _tickets.Add(existing);

            _service.Update(new Ticket { Id = existing.Id, EventId = existing.EventId, UserId = existing.UserId, NumTickets = 9, Price = 45 });

            Assert.Equal(9, existing.NumTickets);
            Assert.Equal(45, existing.Price);
        }

        [Fact]
        public void Delete_RemovesTicket()
        {
            var ticket = TestData.Ticket(TestData.Event(), TestData.User());
            _tickets.Add(ticket);

            _service.Delete(ticket.Id);

            Assert.Empty(_tickets);
        }

        // added after mutation testing

        [Fact]
        public void GetById_And_GetDetails_ReturnTheRightTicket()
        {
            var ev = TestData.Event();
            var first = TestData.Ticket(ev, TestData.User());
            var second = TestData.Ticket(ev, TestData.User("lucy@gmail.com"));
            _tickets.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
            Assert.Same(second, _service.GetDetails(second.Id));
            Assert.Null(_service.GetDetails(Guid.NewGuid()));
        }

        [Fact]
        public void Create_WithoutEvent_KeepsThePriceAndSavesTheTicket()
        {
            var ticket = _service.Create(new Ticket { EventId = null, NumTickets = 2, Price = 7 });

            Assert.Equal(7, ticket.Price);
            Assert.Contains(ticket, _tickets);
        }
    }
}
