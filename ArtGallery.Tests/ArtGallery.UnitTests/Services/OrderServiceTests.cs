using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Helpers;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class OrderServiceTests
    {
        private readonly List<Order> _orders = new();
        private readonly OrderService _service;

        public OrderServiceTests()
        {
            _service = new OrderService(RepositoryMock.Create(_orders).Object);
        }

        [Fact]
        public void GetAll_ForUser_ReturnsOnlyTheirOrders()
        {
            var me = TestData.User();
            _orders.Add(TestData.Order(me));
            _orders.Add(TestData.Order(TestData.User("lucy@gmail.com")));

            var mine = _orders[0];
            Assert.Same(mine, Assert.Single(_service.GetAll(me.Id)));
            Assert.Equal(2, _service.GetAll().Count);
        }

        [Fact]
        public void Update_CopiesFields()
        {
            var existing = TestData.Order();
            _orders.Add(existing);

            _service.Update(new Order
            {
                Id = existing.Id,
                Name = "Jane",
                Surname = "Doe",
                Email = "jane@gmail.com",
                PhoneNumber = "075123456",
                Address = "Partizanska",
                City = "Skopje",
                Country = "Makedonija",
                ShippingMethod = ShippingMethod.ExpressDelivery,
                ShippingPrice = 25,
                Total = 125
            });

            Assert.Equal("Skopje", existing.City);
            Assert.Equal(ShippingMethod.ExpressDelivery, existing.ShippingMethod);
            Assert.Equal(125, existing.Total);
        }

        [Fact]
        public void Update_UnknownOrder_ReturnsNull()
        {
            Assert.Null(_service.Update(new Order { Id = Guid.NewGuid() }));
        }

        [Fact]
        public void Delete_RemovesOrder()
        {
            var order = TestData.Order();
            _orders.Add(order);

            _service.Delete(order.Id);

            Assert.Empty(_orders);
        }

        // added after mutation testing

        [Fact]
        public void GetById_And_GetDetails_ReturnTheRightOrder()
        {
            var first = TestData.Order();
            var second = TestData.Order();
            _orders.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
            Assert.Same(second, _service.GetDetails(second.Id));
            Assert.Null(_service.GetDetails(Guid.NewGuid()));
        }
    }

    public class ShippingPricesTests
    {
        [Theory]
        [InlineData(ShippingMethod.Pickup, 0)]
        [InlineData(ShippingMethod.StandardDelivery, 10)]
        [InlineData(ShippingMethod.ExpressDelivery, 25)]
        public void For_ReturnsPriceForEachMethod(ShippingMethod method, int expected)
        {
            Assert.Equal(expected, ShippingPrices.For(method));
        }

        [Fact]
        public void For_UnknownMethod_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ShippingPrices.For((ShippingMethod)99));
        }
    }
}