using System.Net;
using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    // An artist managing their artworks, and the filter buttons on the search page
    [Collection(UiTestCollection.Name)]
    public class ArtworkManagementTests : UiTestBase
    {
        public ArtworkManagementTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Artist_EditsAnArtwork_AndPutsItUpForSale()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, status: ArtworkStatus.NotForSale);
            var newName = "Bronze " + ApiSeeder.UniqueWord();
            LogInAs(artist);

            Page<ArtworkDetailsPage>().Open(artwork.Id).ClickEdit();
            var edit = Page<EditArtworkPage>();
            Assert.Equal(artwork.Name, edit.CurrentName);
            edit.Change(newName, ArtworkCategory.Sculpture, ArtworkStatus.ForSale, price: 300).Save();

            var details = Page<ArtworkDetailsPage>();
            Assert.Equal(newName, details.Name);
            Assert.Equal("€300", details.PriceText);

            var saved = await Api.GetArtworkAsync(artwork.Id);
            Assert.Equal(ArtworkCategory.Sculpture, saved.Category);
            Assert.Equal(ArtworkStatus.ForSale, saved.Status);
            Assert.Equal(300, saved.Price);
        }

        [Fact]
        public async Task Artist_DeletesAnArtwork()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist);
            LogInAs(artist);

            Page<ArtworkDetailsPage>().Open(artwork.Id).ClickRemove();
            var delete = Page<DeleteConfirmationPage>();
            Assert.Equal("Delete artwork", delete.PageHeading);
            delete.Confirm();

            Driver.Wait().Until(d => !d.Url.Contains("/Artworks/Delete/"));
            Assert.Equal(HttpStatusCode.NotFound, await Api.StatusOfAsync($"api/artworks/{artwork.Id}"));
        }

        [Fact]
        public async Task Artist_PutsAnArtworkUpForSale_ThroughThePriceDialog()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist, status: ArtworkStatus.NotForSale);
            LogInAs(artist);

            Page<ArtworkDetailsPage>().Open(artwork.Id).Sell(450);

            Assert.Equal("€450", Page<ArtworkDetailsPage>().PriceText);
            var saved = await Api.GetArtworkAsync(artwork.Id);
            Assert.Equal(ArtworkStatus.ForSale, saved.Status);
            Assert.Equal(450, saved.Price);
        }

        [Fact]
        public async Task FilterButtons_NarrowDownTheSearchResults()
        {
            var token = ApiSeeder.UniqueWord();
            var artist = await Api.RegisterArtistAsync();
            var sculpture = await Api.CreateArtworkAsync(artist, $"Statue {token}", 200, ArtworkStatus.ForSale, ArtworkCategory.Sculpture);
            await Api.CreateArtworkAsync(artist, $"Sunset {token}", 0, ArtworkStatus.NotForSale, ArtworkCategory.Painting);

            var filter = Page<ArtworkFilterPage>().Open(search: token);
            Assert.Equal(2, filter.ResultCount);

            filter.ClickCategory("Sculptures");
            Driver.Wait().Until(_ => filter.ResultCount == 1);
            Assert.Contains("category=Sculpture", Driver.Url);
            Assert.Equal(new[] { sculpture.Name }, filter.CardNames);

            filter.ClickStatus("Not for sale");     // the only sculpture is for sale
            Driver.Wait().Until(_ => filter.ResultCount == 0);
            Assert.Contains("status=Not-for-sale", Driver.Url);
        }
    }
}
