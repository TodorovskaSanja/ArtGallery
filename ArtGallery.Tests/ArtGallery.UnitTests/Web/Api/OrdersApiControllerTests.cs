using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;

namespace ArtGallery.UnitTests.Web.Api
{
    public class OrdersApiControllerTests
    {
        private readonly Mock<IOrderService> _orderService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly OrdersApiController _controller;

        public OrdersApiControllerTests()
        {
            _controller = new OrdersApiController(_orderService.Object, _userService.Object);
        }

        [Fact]
        public void Get_OwnOrder_ReturnsDtoWithItems()
        {
            var user = TestData.User();
            Setup(_controller, UserWith(user.Email, "User"));
            var order = TestData.Order(user, ShippingMethod.StandardDelivery);
            order.OrderArtworks.Add(new OrderArtwork { ArtworkName = "Sunset", ArtworkPrice = 100 });
            _orderService.Setup(s => s.GetDetails(order.Id)).Returns(order);

            var result = _controller.Get(order.Id);

            Assert.Equal("Sunset", Assert.Single(result.Value.Items).ArtworkName);
        }

        [Fact]
        public void Get_SomeoneElsesOrder_Returns403()
        {
            Setup(_controller, UserWith("user@gmail.com", "User"));
            var order = TestData.Order(TestData.User("other@tgmail.com"));
            _orderService.Setup(s => s.GetDetails(order.Id)).Returns(order);

            Assert.IsType<ForbidResult>(_controller.Get(order.Id).Result);
        }

        [Fact]
        public void Get_AdminCanSeeAnyOrder()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var order = TestData.Order(TestData.User("other@gmail.com"));
            _orderService.Setup(s => s.GetDetails(order.Id)).Returns(order);

            Assert.Equal(order.Id, _controller.Get(order.Id).Value.Id);
        }

        [Fact]
        public void GetAll_Admin_GetsAllOrders()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            _orderService.Setup(s => s.GetAll(null)).Returns(new List<Order> { TestData.Order(), TestData.Order() });

            Assert.Equal(2, _controller.GetAll().Value.Count);
        }
    }
}