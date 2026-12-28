using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class OrderTests : UiTestBase
    {
        public OrderTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task User_SeesTheirOrders_FromTheProfile_AndOpensOne()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, price: 150);
            var user = await Api.RegisterUserAsync();
            var order = await Api.BuyArtworkAsync(user, artwork.Id, ShippingMethod.Pickup);
            LogInAs(user);

            new NavBar(Driver).OpenProfile();
            Page<UserProfilePage>().OpenOrders();
            var orders = Page<OrdersPage>();
            Assert.True(orders.Contains(order.Id));
            Assert.Equal("€150", orders.TotalOf(order.Id));

            orders.OpenOrder(order.Id);
            var details = Page<OrderDetailsPage>();
            Assert.Equal($"Order #{order.Id}", details.OrderHeading);
            Assert.True(details.Contains(artwork.Name));
            Assert.Equal("€150", details.TotalText);
        }

        [Fact]
        public async Task User_WithoutOrders_SeesTheEmptyMessage()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            var orders = Page<OrdersPage>().Open(user.ProfileId);

            Assert.True(orders.ShowsEmptyMessage);
        }
    }
}
