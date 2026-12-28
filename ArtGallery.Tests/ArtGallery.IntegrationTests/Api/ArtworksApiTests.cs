namespace ArtGallery.IntegrationTests.Api
{
    [Collection(IntegrationTestCollection.Name)]
    public class ArtworksApiTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public ArtworksApiTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Create_Returns201WithLocation_AndTheArtworkCanBeReadBack()
        {
            var artist = await _factory.RegisterArtistAsync("Jane", "Doe");

            var response = await artist.Client.PostJsonAsync("/api/artworks", new SaveArtworkDto
            {
                Name = "Sunset",
                Category = ArtworkCategory.Painting,
                Description = "Oil on canvas",
                Year = "2025",
                Status = ArtworkStatus.ForSale,
                Price = 300
            });

            await response.AssertStatusAsync(HttpStatusCode.Created);
            var created = await response.ReadJsonAsync<ArtworkDto>();
            Assert.Equal(artist.ProfileId, created.ArtistId);
            Assert.Equal("Jane Doe", created.ArtistName);
            Assert.EndsWith($"/api/artworks/{created.Id}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            var fetched = await (await _factory.CreateApiClient().GetAsync(response.Headers.Location)).ReadJsonAsync<ArtworkDto>();
            Assert.Equal("Sunset", fetched.Name);
            Assert.Equal(300, fetched.Price);
        }

        [Fact]
        public async Task Responses_ShowEnumsAsText()
        {
            var artist = await _factory.RegisterArtistAsync();
            var artwork = await artist.CreateArtworkAsync(category: ArtworkCategory.Photography, status: ArtworkStatus.ForSale);

            var json = await _factory.CreateApiClient().GetStringAsync($"/api/artworks/{artwork.Id}");

            Assert.Contains("\"category\":\"Photography\"", json);
            Assert.Contains("\"status\":\"ForSale\"", json);
        }

        [Fact]
        public async Task Create_ForSaleWithoutAPrice_Returns400()
        {
            var artist = await _factory.RegisterArtistAsync();

            var response = await artist.Client.PostJsonAsync("/api/artworks", new SaveArtworkDto
            {
                Name = "Free?",
                Category = ArtworkCategory.Print,
                Description = "x",
                Year = "2026",
                Status = ArtworkStatus.ForSale,
                Price = 0
            });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Create_NotForSale_SavesPriceZero()
        {
            var artist = await _factory.RegisterArtistAsync();

            var created = await artist.CreateArtworkAsync(status: ArtworkStatus.NotForSale, price: 500);

            Assert.Equal(0, created.Price);
            Assert.Equal(0, _factory.InDb(db => db.Artworks.AsNoTracking().Single(a => a.Id == created.Id).Price));
        }

        [Fact]
        public async Task Update_ByTheOwner_SavesTheChanges()
        {
            var artist = await _factory.RegisterArtistAsync();
            var artwork = await artist.CreateArtworkAsync(status: ArtworkStatus.NotForSale);

            var response = await artist.Client.PutJsonAsync($"/api/artworks/{artwork.Id}", new SaveArtworkDto
            {
                Name = "Renamed",
                Category = ArtworkCategory.Drawing,
                Description = "Pencil",
                Year = "2024",
                Status = ArtworkStatus.ForSale,
                Price = 80
            });

            await response.AssertStatusAsync(HttpStatusCode.NoContent);
            var saved = _factory.InDb(db => db.Artworks.AsNoTracking().Single(a => a.Id == artwork.Id));
            Assert.Equal("Renamed", saved.Name);
            Assert.Equal(ArtworkCategory.Drawing, saved.Category);
            Assert.Equal(ArtworkStatus.ForSale, saved.Status);
            Assert.Equal(80, saved.Price);
            Assert.Equal(artist.ProfileId, saved.ArtistId);   // not changed by an edit
        }

        [Fact]
        public async Task Update_ByAnotherArtist_Returns403_AndChangesNothing()
        {
            var owner = await _factory.RegisterArtistAsync();
            var other = await _factory.RegisterArtistAsync();
            var artwork = await owner.CreateArtworkAsync(name: "Original");

            var response = await other.Client.PutJsonAsync($"/api/artworks/{artwork.Id}", new SaveArtworkDto
            {
                Name = "Hijacked",
                Category = ArtworkCategory.Painting,
                Description = "x",
                Year = "2026",
                Status = ArtworkStatus.NotForSale
            });

            await response.AssertStatusAsync(HttpStatusCode.Forbidden);
            Assert.Equal("Original", _factory.InDb(db => db.Artworks.AsNoTracking().Single(a => a.Id == artwork.Id).Name));
        }

        [Fact]
        public async Task Sell_PutsANotForSaleArtworkUpForSale()
        {
            var artist = await _factory.RegisterArtistAsync();
            var artwork = await artist.CreateArtworkAsync(status: ArtworkStatus.NotForSale);

            var response = await artist.Client.PostJsonAsync($"/api/artworks/{artwork.Id}/sell", new SellArtworkDto { Price = 450 });

            await response.AssertStatusAsync(HttpStatusCode.NoContent);
            var saved = _factory.InDb(db => db.Artworks.AsNoTracking().Single(a => a.Id == artwork.Id));
            Assert.Equal(ArtworkStatus.ForSale, saved.Status);
            Assert.Equal(450, saved.Price);
        }

        [Fact]
        public async Task Filter_ReturnsOnlyMatchingArtworks()
        {
            var token = ApiHelpers.UniqueToken();
            var artist = await _factory.RegisterArtistAsync();
            var match = await artist.CreateArtworkAsync($"Sunset {token}", ArtworkStatus.ForSale, 100, ArtworkCategory.Painting);
            await artist.CreateArtworkAsync($"Sunrise {token}", ArtworkStatus.NotForSale, 0, ArtworkCategory.Painting);
            await artist.CreateArtworkAsync($"Statue {token}", ArtworkStatus.ForSale, 100, ArtworkCategory.Sculpture);

            var response = await _factory.CreateApiClient()
                .GetAsync($"/api/artworks?category=Painting&status=ForSale&search={token}");

            await response.AssertStatusAsync(HttpStatusCode.OK);
            var result = await response.ReadJsonAsync<List<ArtworkDto>>();
            Assert.Equal(match.Id, Assert.Single(result).Id);
        }

        [Fact]
        public async Task Filter_WithAnUnknownCategory_Returns400()
        {
            var response = await _factory.CreateApiClient().GetAsync("/api/artworks?category=Pottery");

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Delete_ByAdmin_RemovesTheArtwork()
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var artwork = await artist.CreateArtworkAsync();

            var response = await admin.Client.DeleteAsync($"/api/artworks/{artwork.Id}");

            await response.AssertStatusAsync(HttpStatusCode.NoContent);
            await (await _factory.CreateApiClient().GetAsync($"/api/artworks/{artwork.Id}")).AssertStatusAsync(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Get_AnUnknownId_Returns404ProblemDetails()
        {
            var response = await _factory.CreateApiClient().GetAsync($"/api/artworks/{Guid.NewGuid()}");

            await response.AssertStatusAsync(HttpStatusCode.NotFound);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }
}
