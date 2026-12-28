using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class FavoritesTests : UiTestBase
    {
        public FavoritesTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task User_SeesTheirFavourites_FromTheMenu()
        {
            var artist = await Api.RegisterArtistAsync();
            var first = await Api.CreateArtworkAsync(artist);
            var second = await Api.CreateArtworkAsync(artist, status: ArtworkStatus.NotForSale);
            var user = await Api.RegisterUserAsync();
            await Api.AddToFavoritesAsync(user, first.Id);
            await Api.AddToFavoritesAsync(user, second.Id);
            LogInAs(user);

            new NavBar(Driver).OpenFavorites();
            var favorites = Page<FavoritesPage>();

            Assert.True(favorites.Contains(first.Name));
            Assert.True(favorites.Contains(second.Name));
        }

        [Fact]
        public async Task User_RemovesAFavourite_WithTheHeartIcon()
        {
            var artist = await Api.RegisterArtistAsync();
            var artwork = await Api.CreateArtworkAsync(artist);
            var user = await Api.RegisterUserAsync();
            await Api.AddToFavoritesAsync(user, artwork.Id);
            LogInAs(user);

            Page<FavoritesPage>().Open(user.ProfileId).Remove(artwork.Id);

            // Still gone after opening the page again
            var reloaded = Page<FavoritesPage>().Open(user.ProfileId);
            Assert.False(reloaded.Contains(artwork.Name));
            Assert.True(reloaded.ShowsEmptyMessage);
        }
    }
}
