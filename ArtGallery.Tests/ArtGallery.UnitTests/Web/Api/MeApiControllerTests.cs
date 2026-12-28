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
    public class MeApiControllerTests
    {
        private readonly Mock<IUserService> _userService = new();
        private readonly Mock<IArtworkService> _artworkService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly MeApiController _controller;
        private readonly User _user = TestData.User("user@gmail.com");

        public MeApiControllerTests()
        {
            _controller = new MeApiController(
                _userService.Object, _artworkService.Object, _artistService.Object, IdentityMocks.UserManager().Object);
            _userService.Setup(s => s.GetByEmail(_user.Email)).Returns(_user);
            _userService.Setup(s => s.GetWithCart(_user.Id)).Returns(_user);
            Setup(_controller, UserWith(_user.Email, "User"));
        }

        private static CheckoutDto ValidCheckout() => new()
        {
            Name = "Jonathan",
            Surname = "Hale",
            Email = "user@gmail.com",
            PhoneNumber = "070123456",
            Address = "Partizanska",
            City = "Skopje",
            Country = "Makedonija",
            ShippingMethod = ShippingMethod.Pickup
        };

        [Fact]
        public void Get_ReturnsProfile()
        {
            Assert.Equal(_user.Id, _controller.Get().Value.Id);
        }

        [Fact]
        public void Get_WithoutProfile_Returns404()
        {
            Setup(_controller, UserWith("someone@gmail.com", "User"));

            Assert.Equal(404, StatusOf(_controller.Get()));
        }

        [Fact]
        public void AddToCart_ArtworkForSale_Returns204()
        {
            var artwork = TestData.Artwork(status: ArtworkStatus.ForSale);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            Assert.IsType<NoContentResult>(_controller.AddToCart(artwork.Id));
            _userService.Verify(s => s.AddToCart(_user.Email, artwork.Id), Times.Once);
        }

        [Theory]
        [InlineData(ArtworkStatus.NotForSale)]
        [InlineData(ArtworkStatus.Purchased)]
        public void AddToCart_ArtworkNotForSale_Returns409(ArtworkStatus status)
        {
            var artwork = TestData.Artwork(status: status);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            Assert.Equal(409, StatusOf(_controller.AddToCart(artwork.Id)));
            _userService.Verify(s => s.AddToCart(It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public void AddToCart_UnknownArtwork_Returns404()
        {
            Assert.IsType<NotFoundResult>(_controller.AddToCart(Guid.NewGuid()));
        }

        [Fact]
        public void RemoveFromCart_ArtworkNotInCart_Returns404()
        {
            Assert.IsType<NotFoundResult>(_controller.RemoveFromCart(Guid.NewGuid()));
        }

        [Fact]
        public void GetCart_SubtotalCountsOnlyArtworksForSale()
        {
            _user.Cart.Add(TestData.Artwork(status: ArtworkStatus.ForSale, price: 100));
            _user.Cart.Add(TestData.Artwork(status: ArtworkStatus.Purchased, price: 999));

            var cart = _controller.GetCart().Value;

            Assert.Equal(2, cart.Items.Count);
            Assert.Equal(100, cart.Subtotal);
        }

        [Fact]
        public void Checkout_EmptyCart_Returns400()
        {
            var result = _controller.Checkout(ValidCheckout());

            Assert.Equal(400, StatusOf(result));
            _userService.Verify(s => s.Checkout(It.IsAny<Guid>(), It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void Checkout_WithItems_Returns201WithOrder()
        {
            _user.Cart.Add(TestData.Artwork(status: ArtworkStatus.ForSale, price: 100));
            _userService.Setup(s => s.Checkout(_user.Id, It.IsAny<Order>()))
                .Returns((Guid id, Order o) => { o.Id = Guid.NewGuid(); o.Total = 100; return o; });

            var result = _controller.Checkout(ValidCheckout());

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("OrdersApi", created.ControllerName);
            Assert.Equal(100, Assert.IsType<OrderDto>(created.Value).Total);
        }

        [Fact]
        public void Follow_UnknownArtist_Returns404()
        {
            Assert.IsType<NotFoundResult>(_controller.Follow(Guid.NewGuid()));
        }

        [Fact]
        public void Follow_ExistingArtist_Returns204()
        {
            var artist = TestData.Artist();
            _artistService.Setup(s => s.GetById(artist.Id)).Returns(artist);

            Assert.IsType<NoContentResult>(_controller.Follow(artist.Id));
            _artistService.Verify(s => s.Follow(_user.Email, artist.Id), Times.Once);
        }
    }
}
