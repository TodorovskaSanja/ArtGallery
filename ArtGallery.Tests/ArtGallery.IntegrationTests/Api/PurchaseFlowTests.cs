namespace ArtGallery.IntegrationTests.Api
{
    // the shopping flow from start to finish
    [Collection(IntegrationTestCollection.Name)]
    public class PurchaseFlowTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public PurchaseFlowTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Checkout_BuysTheCart_AndTheServerCalculatesTheTotal()
        {
            var artist = await _factory.RegisterArtistAsync();
            var user = await _factory.RegisterUserAsync();
            var first = await artist.CreateArtworkAsync(price: 120);
            var second = await artist.CreateArtworkAsync(price: 80);

            await (await user.Client.PostAsync($"/api/me/cart/{first.Id}", null)).AssertStatusAsync(HttpStatusCode.NoContent);
            await (await user.Client.PostAsync($"/api/me/cart/{second.Id}", null)).AssertStatusAsync(HttpStatusCode.NoContent);

            var cart = await (await user.Client.GetAsync("/api/me/cart")).ReadJsonAsync<CartDto>();
            Assert.Equal(2, cart.Items.Count);
            Assert.Equal(200, cart.Subtotal);

            var response = await user.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout(ShippingMethod.ExpressDelivery));

            await response.AssertStatusAsync(HttpStatusCode.Created);
            var order = await response.ReadJsonAsync<OrderDto>();
            Assert.Equal(25, order.ShippingPrice);
            Assert.Equal(225, order.Total);
            Assert.Equal(2, order.Items.Count);
            Assert.Equal(user.ProfileId, order.UserId);

            // everything that should change after a purchase did change.
            var artworkAfter = await (await _factory.CreateApiClient().GetAsync($"/api/artworks/{first.Id}")).ReadJsonAsync<ArtworkDto>();
            Assert.Equal(ArtworkStatus.Purchased, artworkAfter.Status);

            var cartAfter = await (await user.Client.GetAsync("/api/me/cart")).ReadJsonAsync<CartDto>();
            Assert.Empty(cartAfter.Items);

            var orders = await (await user.Client.GetAsync("/api/orders")).ReadJsonAsync<List<OrderDto>>();
            Assert.Equal(order.Id, Assert.Single(orders).Id);

            await (await user.Client.GetAsync($"/api/orders/{order.Id}")).AssertStatusAsync(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Checkout_WithPickup_HasNoShippingCost()
        {
            var artist = await _factory.RegisterArtistAsync();
            var user = await _factory.RegisterUserAsync();
            var artwork = await artist.CreateArtworkAsync(price: 60);
            await user.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);

            var order = await (await user.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout(ShippingMethod.Pickup))).ReadJsonAsync<OrderDto>();

            Assert.Equal(0, order.ShippingPrice);
            Assert.Equal(60, order.Total);
        }

        [Fact]
        public async Task APurchasedArtwork_CannotBeAddedToACartAgain()
        {
            var artist = await _factory.RegisterArtistAsync();
            var buyer = await _factory.RegisterUserAsync();
            var lateBuyer = await _factory.RegisterUserAsync();
            var artwork = await artist.CreateArtworkAsync();
            await buyer.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);
            await (await buyer.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout())).AssertStatusAsync(HttpStatusCode.Created);

            var response = await lateBuyer.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);

            await response.AssertStatusAsync(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task AnArtworkBoughtBySomeoneElse_IsSkippedAtCheckout()
        {
            var artist = await _factory.RegisterArtistAsync();
            var first = await _factory.RegisterUserAsync();
            var second = await _factory.RegisterUserAsync();
            var artwork = await artist.CreateArtworkAsync(price: 100);
            var other = await artist.CreateArtworkAsync(price: 40);

            // both have the same artwork in their cart; the first one checks out first.
            await first.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);
            await second.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);
            await second.Client.PostAsync($"/api/me/cart/{other.Id}", null);
            await (await first.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout())).AssertStatusAsync(HttpStatusCode.Created);

            var order = await (await second.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout(ShippingMethod.Pickup))).ReadJsonAsync<OrderDto>();

            Assert.Equal(40, order.Total);
            Assert.Equal(other.Name, Assert.Single(order.Items).ArtworkName);
        }

        [Fact]
        public async Task Checkout_WithAnEmptyCart_Returns400()
        {
            var user = await _factory.RegisterUserAsync();

            var response = await user.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout());

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task AnotherUser_CannotSeeTheOrder_ButAnAdminCan()
        {
            var artist = await _factory.RegisterArtistAsync();
            var buyer = await _factory.RegisterUserAsync();
            var stranger = await _factory.RegisterUserAsync();
            var admin = await _factory.LoginAdminAsync();
            var artwork = await artist.CreateArtworkAsync();
            await buyer.Client.PostAsync($"/api/me/cart/{artwork.Id}", null);
            var order = await (await buyer.Client.PostJsonAsync("/api/me/checkout", TestData.Checkout())).ReadJsonAsync<OrderDto>();

            await (await stranger.Client.GetAsync($"/api/orders/{order.Id}")).AssertStatusAsync(HttpStatusCode.Forbidden);
            await (await admin.Client.GetAsync($"/api/orders/{order.Id}")).AssertStatusAsync(HttpStatusCode.OK);

            var strangersOrders = await (await stranger.Client.GetAsync("/api/orders")).ReadJsonAsync<List<OrderDto>>();
            Assert.Empty(strangersOrders);
        }

        [Fact]
        public async Task FavouritesAndFollowing_AreSavedPerUser()
        {
            var artist = await _factory.RegisterArtistAsync();
            var user = await _factory.RegisterUserAsync();
            var artwork = await artist.CreateArtworkAsync(status: ArtworkStatus.NotForSale);

            await (await user.Client.PostAsync($"/api/me/favorites/{artwork.Id}", null)).AssertStatusAsync(HttpStatusCode.NoContent);
            await (await user.Client.PostAsync($"/api/me/following/{artist.ProfileId}", null)).AssertStatusAsync(HttpStatusCode.NoContent);

            var favorites = await (await user.Client.GetAsync("/api/me/favorites")).ReadJsonAsync<List<ArtworkDto>>();
            Assert.Equal(artwork.Id, Assert.Single(favorites).Id);

            var following = await (await user.Client.GetAsync("/api/me/following")).ReadJsonAsync<List<ArtistSummaryDto>>();
            Assert.Equal(1, Assert.Single(following).NumFollowers);

            await (await user.Client.DeleteAsync($"/api/me/following/{artist.ProfileId}")).AssertStatusAsync(HttpStatusCode.NoContent);
            var artistAfter = await (await _factory.CreateApiClient().GetAsync($"/api/artists/{artist.ProfileId}")).ReadJsonAsync<ArtistDto>();
            Assert.Equal(0, artistAfter.NumFollowers);
        }
    }
}
