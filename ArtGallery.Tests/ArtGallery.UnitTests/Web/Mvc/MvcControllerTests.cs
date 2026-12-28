using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Controllers;
using ArtGallery.Web.Extensions;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;

namespace ArtGallery.UnitTests.Web.Mvc
{
    public class EventsControllerTests
    {
        private readonly Mock<IEventService> _eventService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly EventsController _controller;

        public EventsControllerTests()
        {
            _controller = new EventsController(_eventService.Object, _artistService.Object);
            Setup(_controller, UserWith("artist@gmail.com", "Artist"));
        }

        private static Event NewEvent() => new()
        {
            Name = "Opening",
            Description = "New works",
            StartTime = DateTime.Now.AddDays(3)
        };

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        public void Create_DurationOutOfRange_ShowsFormAgainWithError(int hours)
        {
            var result = _controller.Create(NewEvent(), hours);

            var view = Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.True(_controller.ModelState.ContainsKey(nameof(Event.Duration)));
            Assert.IsType<Event>(view.Model);
            _eventService.Verify(s => s.Create(It.IsAny<Event>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Create_Valid_RedirectsToDetailsWithMessage()
        {
            var id = Guid.NewGuid();
            _eventService.Setup(s => s.Create(It.IsAny<Event>(), "artist@gmail.com"))
                .Returns((Event e, string email) => { e.Id = id; return e; });

            var result = _controller.Create(NewEvent(), 3);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(EventsController.Details), redirect.ActionName);
            Assert.Equal(id, redirect.RouteValues["id"]);
            Assert.NotNull(_controller.TempData["alertMessage"]);
            _eventService.Verify(s => s.Create(It.Is<Event>(e => e.Duration == TimeSpan.FromHours(3)), "artist@gmail.com"), Times.Once);
        }

        [Fact]
        public void Details_NoId_ReturnsBadRequest()
        {
            Assert.IsType<BadRequestResult>(_controller.Details(null));
        }

        [Fact]
        public void Details_UnknownEvent_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(_controller.Details(Guid.NewGuid()));
        }

        [Fact]
        public void RejectEvent_RedirectsToDetails()
        {
            var id = Guid.NewGuid();
            _eventService.Setup(s => s.Reject(id, "No space")).Returns(true);

            var result = _controller.RejectEvent(id, "No space");

            Assert.Equal(nameof(EventsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }
    }

    public class ArtworksControllerTests
    {
        private readonly Mock<IArtworkService> _artworkService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly ArtworksController _controller;

        public ArtworksControllerTests()
        {
            _controller = new ArtworksController(_artworkService.Object, _userService.Object, _artistService.Object);
        }

        [Fact]
        public void Details_NoId_ReturnsBadRequest()
        {
            Setup(_controller);

            Assert.IsType<BadRequestResult>(_controller.Details(null));
        }

        [Fact]
        public void Details_UnknownArtwork_ReturnsNotFound()
        {
            Setup(_controller);

            Assert.IsType<NotFoundResult>(_controller.Details(Guid.NewGuid()));
        }

        [Fact]
        public void Details_ForUser_PutsFavouritesAndCartInViewBag()
        {
            Setup(_controller, UserWith("user@gmail.com", "User"));
            var artwork = TestData.Artwork();
            var user = TestData.User();
            user.FavoriteArtworks.Add(artwork);
            _artworkService.Setup(s => s.GetDetails(artwork.Id)).Returns(artwork);
            _userService.Setup(s => s.GetWithRelationsByEmail("user@gmail.com")).Returns(user);

            var result = Assert.IsType<ViewResult>(_controller.Details(artwork.Id));

            Assert.Same(artwork, result.Model);
            Assert.Contains(artwork.Id, (List<Guid>)_controller.ViewBag.favs);
            Assert.Empty((List<Guid>)_controller.ViewBag.cart);
        }

        [Fact]
        public void Favorite_SavesFavouriteAndRemembersItInSession()
        {
            var session = Setup(_controller, UserWith("user@gmail.com", "User"));
            var id = Guid.NewGuid();

            var result = _controller.Favorite(id);

            Assert.IsType<RedirectToActionResult>(result);
            _userService.Verify(s => s.FavoriteArtwork("user@gmail.com", id), Times.Once);
            Assert.Contains(id, session.GetIdList(SessionKeys.FavoriteArtworks));
        }

        [Fact]
        public void SellArtwork_UnknownArtwork_RedirectsToIndex()
        {
            Setup(_controller, UserWith("artist@gmail.com", "Artist"));
            _artworkService.Setup(s => s.Sell(It.IsAny<Guid>(), 100)).Returns(false);

            var result = _controller.SellArtwork(Guid.NewGuid(), 100);

            Assert.Equal(nameof(ArtworksController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }
    }

    public class UsersControllerTests
    {
        private readonly Mock<IUserService> _userService = new();
        private readonly UsersController _controller;

        public UsersControllerTests()
        {
            var userManager = IdentityMocks.UserManager();
            _controller = new UsersController(_userService.Object, userManager.Object, IdentityMocks.SignInManager(userManager).Object);
        }

        [Fact]
        public void Checkout_WithoutUserId_ReturnsBadRequest()
        {
            Setup(_controller, UserWith("user@gmail.com", "User"));

            Assert.IsType<BadRequestResult>(_controller.Checkout(new Order()));
        }

        [Fact]
        public void Checkout_Valid_ClearsSessionCartAndRedirectsToOrder()
        {
            var session = Setup(_controller, UserWith("user@gmail.com", "User"));
            session.SetIdList(SessionKeys.Cart, new[] { Guid.NewGuid() });
            var user = TestData.User();
            _userService.Setup(s => s.GetByEmail("user@gmail.com")).Returns(user);   // the logged-in user owns the cart
            var orderId = Guid.NewGuid();
            _userService.Setup(s => s.Checkout(user.Id, It.IsAny<Order>()))
                .Returns((Guid id, Order o) => { o.Id = orderId; return o; });

            var result = _controller.Checkout(new Order { UserId = user.Id, ShippingMethod = ShippingMethod.Pickup });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Orders", redirect.ControllerName);
            Assert.Equal(orderId, redirect.RouteValues["id"]);
            Assert.Empty(session.GetIdList(SessionKeys.Cart));
        }

        [Fact]
        public void Checkout_Invalid_ShowsFormAgainWithCartSummary()
        {
            Setup(_controller, UserWith("user@gmail.com", "User"));
            var user = TestData.User();
            user.Cart.Add(TestData.Artwork(price: 100));
            user.Cart.Add(TestData.Artwork(price: 50));
            _userService.Setup(s => s.GetByEmail("user@gmail.com")).Returns(user);   // the logged-in user owns the cart
            _userService.Setup(s => s.GetWithCart(user.Id)).Returns(user);
            _controller.ModelState.AddModelError("Address", "Required");

            var result = _controller.Checkout(new Order { UserId = user.Id });

            Assert.IsType<ViewResult>(result);
            Assert.Equal(150, (int)_controller.ViewBag.subtotal);
            _userService.Verify(s => s.Checkout(It.IsAny<Guid>(), It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void Details_UnknownUser_ReturnsNotFound()
        {
            Setup(_controller);

            Assert.IsType<NotFoundResult>(_controller.Details(Guid.NewGuid()));
        }
    }
}
