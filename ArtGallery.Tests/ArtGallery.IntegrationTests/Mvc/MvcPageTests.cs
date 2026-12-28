namespace ArtGallery.IntegrationTests.Mvc
{
    // the pages through the full pipeline - routing, controllers, Razor views and the layout
    [Collection(IntegrationTestCollection.Name)]
    public class MvcPageTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public MvcPageTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/Home/About")]
        [InlineData("/Artworks")]
        [InlineData("/Artists")]
        [InlineData("/Events")]
        [InlineData("/Account/Login")]
        [InlineData("/Account/Register?id=1")]
        [InlineData("/Account/Register?id=2")]
        public async Task PublicPages_LoadAsHtml(string url)
        {
            var response = await _factory.CreateApiClient().GetAsync(url);

            await response.AssertStatusAsync(HttpStatusCode.OK);
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("/Artworks/Create")]
        [InlineData("/Events/Create")]
        public async Task ProtectedPages_RedirectAnonymousVisitorsToTheLoginPage(string url)
        {
            var response = await _factory.CreateApiClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
            Assert.Contains("ReturnUrl=", response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task AnArtworkCreatedThroughTheApi_ShowsUpOnTheWebsite()
        {
            var artist = await _factory.RegisterArtistAsync();
            var artwork = await artist.CreateArtworkAsync(name: $"Website check {ApiHelpers.UniqueToken()}");
            var client = _factory.CreateApiClient();

            var listPage = await client.GetStringAsync("/Artworks");
            var detailsPage = await client.GetStringAsync($"/Artworks/Details/{artwork.Id}");

            Assert.Contains(artwork.Name, listPage);
            Assert.Contains(artwork.Name, detailsPage);
        }

        [Fact]
        public async Task AnApprovedEvent_ShowsUpOnTheEventsPage()
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var ev = await artist.CreateEventAsync();
            await (await admin.Client.PostAsync($"/api/events/{ev.Id}/approve", null)).AssertStatusAsync(HttpStatusCode.NoContent);

            var page = await _factory.CreateApiClient().GetStringAsync("/Events");

            Assert.Contains(ev.Name, page);
        }

        [Fact]
        public async Task Details_OfAnUnknownArtwork_Returns404()
        {
            var response = await _factory.CreateApiClient().GetAsync($"/Artworks/Details/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
