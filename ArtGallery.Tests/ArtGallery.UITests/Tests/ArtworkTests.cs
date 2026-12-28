using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class ArtworkTests : UiTestBase
    {
        public ArtworkTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Artist_CanAddAnArtworkForSale_ThroughTheForm()
        {
            var artist = await Api.RegisterArtistAsync("Jane", "Doe");
            var name = "Flowers " + ApiSeeder.UniqueWord();
            LogInAs(artist);

            var form = Page<CreateArtworkPage>().Open();
            form.Fill(name, ArtworkCategory.Sculpture, "2025", "Bronze, 40 cm.", ArtworkStatus.ForSale, price: 250);
            form.Save();

            Driver.WaitForUrlContaining("/Artworks/Details/");
            var details = Page<ArtworkDetailsPage>();
            Assert.Equal(name, details.Name);
            Assert.Equal("€250", details.PriceText);
            Assert.Contains("Jane Doe", Driver.PageSource);
        }

        [Fact]
        public async Task PriceField_IsOnlyShownForArtworksForSale()
        {
            LogInAs(await Api.RegisterArtistAsync());
            var form = Page<CreateArtworkPage>().Open();

            Assert.False(form.PriceFieldVisible);

            form.SelectStatus(ArtworkStatus.ForSale);
            Assert.True(form.PriceFieldVisible);

            form.SelectStatus(ArtworkStatus.NotForSale);
            Assert.False(form.PriceFieldVisible);
        }

        [Fact]
        public async Task Search_FindsAnArtworkByName()
        {
            var artist = await Api.RegisterArtistAsync();
            var name = ApiSeeder.UniqueWord();
            await Api.CreateArtworkAsync(artist, name);
            await Api.CreateArtworkAsync(artist, ApiSeeder.UniqueWord());   // must not be found

            var page = Page<ArtworksPage>().Open();
            page.Search(name, pressEnter: true);

            Assert.Equal(new[] { name }, page.CardNames);
        }

        [Fact]
        public async Task Visitor_SeesThePrice_ButNoButtonToBuy()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, price: 120);

            var details = Page<ArtworkDetailsPage>().Open(artwork.Id);

            Assert.Equal(artwork.Name, details.Name);
            Assert.Equal("€120", details.PriceText);
            Assert.False(details.CanAcquire);
        }

        [Fact]
        public async Task User_CanAddAnArtworkToFavourites()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, status: ArtworkStatus.NotForSale);
            LogInAs(await Api.RegisterUserAsync());

            var details = Page<ArtworkDetailsPage>().Open(artwork.Id);
            details.AddToFavorites();

            Assert.True(Page<ArtworkDetailsPage>().Open(artwork.Id).IsFavorite);    // still there after reloading
        }
    }
}
