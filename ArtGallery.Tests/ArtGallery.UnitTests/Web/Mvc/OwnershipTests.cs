using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;

namespace ArtGallery.UnitTests.Web.Mvc
{
    public class TicketsControllerOwnershipTests
    {
        private readonly Mock<ITicketService> _ticketService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly TicketsController _controller;
        private readonly User _me = TestData.User("me@gmail.com");
        private readonly User _someoneElse = TestData.User("other@gmail.com");

        public TicketsControllerOwnershipTests()
        {
            _controller = new TicketsController(_ticketService.Object, new Mock<IEventService>().Object, _userService.Object);
            Setup(_controller, UserWith("me@gmail.com", "User"));
            _userService.Setup(s => s.GetByEmail("me@gmail.com")).Returns(_me);
        }

        private Ticket TicketOf(User owner)
        {
            var ticket = TestData.Ticket(TestData.Event(), owner);
            _ticketService.Setup(s => s.GetById(ticket.Id)).Returns(ticket);
            _ticketService.Setup(s => s.GetDetails(ticket.Id)).Returns(ticket);
            return ticket;
        }

        [Fact]
        public void Delete_SomeoneElsesTicket_ReturnsNotFound_AndKeepsIt()
        {
            var ticket = TicketOf(_someoneElse);

            Assert.IsType<NotFoundResult>(_controller.Delete(ticket.Id));
            Assert.IsType<NotFoundResult>(_controller.DeleteConfirmed(ticket.Id));
            _ticketService.Verify(s => s.Delete(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public void Delete_OwnTicket_DeletesIt_AndGoesBackToOwnTickets()
        {
            var ticket = TicketOf(_me);

            var result = Assert.IsType<RedirectToActionResult>(_controller.DeleteConfirmed(ticket.Id));

            _ticketService.Verify(s => s.Delete(ticket.Id), Times.Once);
            Assert.Equal(nameof(TicketsController.Index), result.ActionName);
            Assert.Equal(_me.Id, result.RouteValues["id"]);
        }

        [Fact]
        public void Admin_CanDeleteAnyonesTicket()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var ticket = TicketOf(_someoneElse);

            _controller.DeleteConfirmed(ticket.Id);

            _ticketService.Verify(s => s.Delete(ticket.Id), Times.Once);
        }

        [Fact]
        public void Details_SomeoneElsesTicket_ReturnsNotFound()
        {
            var ticket = TicketOf(_someoneElse);

            Assert.IsType<NotFoundResult>(_controller.Details(ticket.Id));
        }

        [Fact]
        public void Index_SomeoneElsesTickets_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(_controller.Index(_someoneElse.Id));
            _ticketService.Verify(s => s.GetAll(It.IsAny<Guid?>()), Times.Never);
        }

        [Fact]
        public void Index_WithoutId_ShowsOnlyOwnTickets()
        {
            _controller.Index(null);

            _ticketService.Verify(s => s.GetAll(_me.Id), Times.Once);
        }
    }

    public class OrdersControllerOwnershipTests
    {
        private readonly Mock<IOrderService> _orderService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly OrdersController _controller;
        private readonly User _me = TestData.User("me@gmail.com");

        public OrdersControllerOwnershipTests()
        {
            _controller = new OrdersController(_orderService.Object, _userService.Object);
            Setup(_controller, UserWith("me@gmail.com", "User"));
            _userService.Setup(s => s.GetByEmail("me@gmail.com")).Returns(_me);
        }

        [Fact]
        public void Details_SomeoneElsesOrder_ReturnsNotFound()
        {
            var order = TestData.Order(TestData.User("other@gmail.com"));
            _orderService.Setup(s => s.GetDetails(order.Id)).Returns(order);

            Assert.IsType<NotFoundResult>(_controller.Details(order.Id));
        }

        [Fact]
        public void Details_OwnOrder_ShowsIt()
        {
            var order = TestData.Order(_me);
            _orderService.Setup(s => s.GetDetails(order.Id)).Returns(order);

            Assert.Same(order, Assert.IsType<ViewResult>(_controller.Details(order.Id)).Model);
        }

        [Fact]
        public void Index_SomeoneElsesOrders_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(_controller.Index(Guid.NewGuid()));
            _orderService.Verify(s => s.GetAll(It.IsAny<Guid?>()), Times.Never);
        }
    }

    public class UsersControllerOwnershipTests
    {
        private readonly Mock<IUserService> _userService = new();
        private readonly UsersController _controller;
        private readonly User _me = TestData.User("me@gmail.com");
        private readonly User _someoneElse = TestData.User("other@gmail.com");

        public UsersControllerOwnershipTests()
        {
            var userManager = IdentityMocks.UserManager();
            _controller = new UsersController(_userService.Object, userManager.Object, IdentityMocks.SignInManager(userManager).Object);
            Setup(_controller, UserWith("me@gmail.com", "User"));
            _userService.Setup(s => s.GetByEmail("me@gmail.com")).Returns(_me);
            _userService.Setup(s => s.GetWithCart(It.IsAny<Guid>())).Returns(_someoneElse);
            _userService.Setup(s => s.GetWithFavorites(It.IsAny<Guid>())).Returns(_someoneElse);
            _userService.Setup(s => s.GetById(_someoneElse.Id)).Returns(_someoneElse);
        }

        [Fact]
        public void Checkout_WithSomeoneElsesUserId_ReturnsNotFound_AndPlacesNoOrder()
        {
            var result = _controller.Checkout(new Order { UserId = _someoneElse.Id });

            Assert.IsType<NotFoundResult>(result);
            _userService.Verify(s => s.Checkout(It.IsAny<Guid>(), It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void Edit_SomeoneElsesProfile_ReturnsNotFound_AndSavesNothing()
        {
            Assert.IsType<NotFoundResult>(_controller.Edit(_someoneElse.Id));
            Assert.IsType<NotFoundResult>(_controller.Edit(_someoneElse));
            _userService.Verify(s => s.Update(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public void CartFavouritesAndCheckoutPages_OfSomeoneElse_ReturnNotFound()
        {
            Assert.IsType<NotFoundResult>(_controller.Cart(_someoneElse.Id));
            Assert.IsType<NotFoundResult>(_controller.Favorites(_someoneElse.Id));
            Assert.IsType<NotFoundResult>(_controller.Checkout(_someoneElse.Id));
            Assert.IsType<NotFoundResult>(_controller.Delete(_someoneElse.Id));
        }
    }
}
