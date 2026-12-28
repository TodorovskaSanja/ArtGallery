namespace ArtGallery.IntegrationTests.Api
{
    // roles and authentication across the whole request pipeline
    [Collection(IntegrationTestCollection.Name)]
    public class AuthorizationTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public AuthorizationTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData("/api/artworks")]
        [InlineData("/api/artists")]
        [InlineData("/api/events")]
        public async Task PublicEndpoints_WorkWithoutAToken(string url)
        {
            var response = await _factory.CreateApiClient().GetAsync(url);

            await response.AssertStatusAsync(HttpStatusCode.OK);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("/api/me")]
        [InlineData("/api/me/cart")]
        [InlineData("/api/orders")]
        [InlineData("/api/tickets")]
        [InlineData("/api/users")]
        [InlineData("/api/events/pending")]
        public async Task ProtectedEndpoints_WithoutAToken_Return401_NotARedirect(string url)
        {
            var response = await _factory.CreateApiClient().GetAsync(url);

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData("/api/users")]
        [InlineData("/api/events/pending")]
        public async Task AdminEndpoints_ForAUser_Return403(string url)
        {
            var user = await _factory.RegisterUserAsync();

            var response = await user.Client.GetAsync(url);

            await response.AssertStatusAsync(HttpStatusCode.Forbidden);
        }

        [Theory]
        [InlineData("/api/me")]
        [InlineData("/api/orders")]
        [InlineData("/api/tickets")]
        public async Task UserEndpoints_ForAnArtist_Return403(string url)
        {
            var artist = await _factory.RegisterArtistAsync();

            var response = await artist.Client.GetAsync(url);

            await response.AssertStatusAsync(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task CreatingAnArtwork_AsAUser_Returns403()
        {
            var user = await _factory.RegisterUserAsync();

            var response = await user.Client.PostJsonAsync("/api/artworks", new SaveArtworkDto
            {
                Name = "Not mine",
                Category = ArtworkCategory.Drawing,
                Description = "x",
                Year = "2026",
                Status = ArtworkStatus.NotForSale
            });

            await response.AssertStatusAsync(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Admin_CanListUsers_IncludingANewOne()
        {
            var admin = await _factory.LoginAdminAsync();
            var user = await _factory.RegisterUserAsync();

            var response = await admin.Client.GetAsync("/api/users");

            await response.AssertStatusAsync(HttpStatusCode.OK);
            var users = await response.ReadJsonAsync<List<UserDto>>();
            Assert.Contains(users, u => u.Id == user.ProfileId);
        }

        [Fact]
        public async Task TheWebsiteLoginCookie_IsIgnoredByTheApi()
        {
            // a request with a cookie but no bearer token must still be anonymous for the API
            var client = _factory.CreateApiClient();
            client.DefaultRequestHeaders.Add("Cookie", ".AspNetCore.Identity.Application=fake-cookie-value");

            var response = await client.GetAsync("/api/me");

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }
    }
}
