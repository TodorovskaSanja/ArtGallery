using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    // Buying an artwork through the website, from the details page to the order confirmation
    [Collection(UiTestCollection.Name)]
    public class PurchaseTests : UiTestBase
    {
        public PurchaseTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task User_CanBuyAnArtwork_FromDetailsPageToOrderConfirmation()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, price: 150);
            var user = await Api.RegisterUserAsync("Jonathan", "Hale");
            LogInAs(user);

            // add to cart on the details page
            Page<ArtworkDetailsPage>().Open(artwork.Id).Acquire();

            new NavBar(Driver).OpenCart();
            var cart = Page<CartPage>();
            Driver.WaitForUrlContaining("/Users/Cart/");
            Assert.True(cart.Contains(artwork.Name));
            Assert.Equal("€150", cart.TotalText);
            cart.ClickCheckout();

            // checkout
            var checkout = Page<CheckoutPage>();
            Assert.Equal("Jonathan", checkout.PrefilledName);
            Assert.Equal(user.Email, checkout.PrefilledEmail);
            checkout.FillShippingDetails("Partizanska 1", "070123456", "Skopje", "1000", "North Macedonia")
                    .ChooseShipping(ShippingMethod.ExpressDelivery);
            Assert.Equal("€25", checkout.ShippingText);
            Assert.Equal("€175", checkout.TotalText);
            checkout.GoToPayment().PayWithCard();

            // order confirmation
            Driver.WaitForUrlContaining("/Orders/Details/");
            var order = Page<OrderDetailsPage>();
            Assert.True(order.ShowsThankYouMessage);
            Assert.True(order.Contains(artwork.Name));
            Assert.Equal("€175", order.TotalText);

            // artwork is sold
            Assert.Equal("Sold", Page<ArtworkDetailsPage>().Open(artwork.Id).PriceText);
            Assert.Equal(ArtworkStatus.Purchased, (await Api.GetArtworkAsync(artwork.Id)).Status);
        }

        [Fact]
        public async Task Checkout_WithMissingDetails_ShowsAnAlert_AndStaysOnTheForm()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist);
            var user = await Api.RegisterUserAsync();
            await Api.AddToCartAsync(user, artwork.Id);
            LogInAs(user);
            Page<CartPage>().Open(user.ProfileId).ClickCheckout();

            var checkout = Page<CheckoutPage>();
            checkout.FillShippingDetails("", "070123456", "Skopje", "1000", "North Macedonia");   // no address
            checkout.ClickProceedToPayment();

            var alert = Driver.WaitForAlert();
            Assert.Equal("Invalid input. Please fix your input before proceeding.", alert.Text);
            alert.Accept();
            Assert.False(checkout.PaymentFormVisible);
        }

        [Fact]
        public async Task Checkout_WithInvalidCardDetails_ShowsAnAlert()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist);
            var user = await Api.RegisterUserAsync();
            await Api.AddToCartAsync(user, artwork.Id);
            LogInAs(user);
            Page<CartPage>().Open(user.ProfileId).ClickCheckout();

            var checkout = Page<CheckoutPage>();
            checkout.FillShippingDetails("Partizanska 1", "070123456", "Skopje", "1000", "North Macedonia")
                    .GoToPayment()
                    .PayWithCard(cvv: "12");    // CVV must have 3 digits

            var alert = Driver.WaitForAlert();
            Assert.Equal("Invalid card info", alert.Text);
            alert.Accept();
            Assert.Contains("/Users/Checkout/", Driver.Url);
            Assert.Equal(ArtworkStatus.ForSale, (await Api.GetArtworkAsync(artwork.Id)).Status);
        }

        [Fact]
        public async Task RemovingAnItemFromTheCart_UpdatesTheTotalWithoutReloading()
        {
            var artist = await Api.RegisterArtistAsync();
            var first = await Api.CreateArtworkAsync(artist, price: 100);
            var second = await Api.CreateArtworkAsync(artist, price: 40);
            var user = await Api.RegisterUserAsync();
            await Api.AddToCartAsync(user, first.Id);
            await Api.AddToCartAsync(user, second.Id);
            LogInAs(user);

            var cart = Page<CartPage>().Open(user.ProfileId);
            Assert.Equal("€140", cart.TotalText);

            cart.Remove(first.Id);

            Assert.Equal("€40", cart.TotalText);
            Assert.False(cart.Contains(first.Name));
            Assert.True(cart.Contains(second.Name));
        }

        [Fact]
        public async Task RemovingTheLastItem_ShowsTheEmptyCartMessage()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist);
            var user = await Api.RegisterUserAsync();
            await Api.AddToCartAsync(user, artwork.Id);
            LogInAs(user);

            var cart = Page<CartPage>().Open(user.ProfileId);
            cart.Remove(artwork.Id);

            Driver.Wait().Until(_ => cart.ShowsEmptyMessage);
        }
    }
}
