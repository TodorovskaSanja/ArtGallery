using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class ArtworkServiceTests
    {
        private readonly List<Artwork> _artworks = new();
        private readonly List<Artist> _artists = new();
        private readonly Mock<IRepository<Artwork>> _artworkRepo;
        private readonly ArtworkService _service;

        public ArtworkServiceTests()
        {
            _artworkRepo = RepositoryMock.Create(_artworks);
            _service = new ArtworkService(_artworkRepo.Object, RepositoryMock.Create(_artists).Object);
        }

        [Fact]
        public void GetAllWithArtists_ReturnsAllArtworks()
        {
            var first = new Artwork() { Id = Guid.NewGuid(), Name = "First" };
            first.Artist = new Artist();
            var second = new Artwork() { Id = Guid.NewGuid(), Name = "Second" };
            second.Artist = new Artist();
            _artworks.AddRange(new[] { first, second });

            var result = _service.GetAllWithArtists();
            
            Assert.Equal(2, result.Count);
            var firstItem = result.Single(i => i.Id == first.Id);
            Assert.NotNull(firstItem.Artist);
            var secondItem = result.Single(i => i.Id == second.Id);
            Assert.NotNull(secondItem.Artist);
        }

        [Fact]
        public void Create_SetsArtistIdAndName()
        {
            var artist = TestData.Artist(name: "Jane", surname: "Doe");
            _artists.Add(artist);

            var created = _service.Create(new Artwork { Name = "Sunset", Status = ArtworkStatus.ForSale, Price = 150 }, artist.Email);

            Assert.NotNull(created);
            Assert.Equal(artist.Id, created.ArtistId);
            Assert.Equal("Jane Doe", created.ArtistName);
            Assert.Equal(150, created.Price);
            Assert.Contains(created, _artworks);
        }

        [Fact]
        public void Create_NotForSale_SetsPriceToZero()
        {
            var artist = TestData.Artist();
            _artists.Add(artist);

            var created = _service.Create(new Artwork { Name = "Sunset", Status = ArtworkStatus.NotForSale, Price = 999 }, artist.Email);

            Assert.Equal(0, created.Price);
        }

        [Fact]
        public void Create_UnknownArtist_ReturnsNullAndSavesNothing()
        {
            var created = _service.Create(new Artwork { Name = "Sunset" }, "unknown@gmail.com");

            Assert.Null(created);
            _artworkRepo.Verify(r => r.Insert(It.IsAny<Artwork>()), Times.Never);
        }

        [Fact]
        public void Update_CopiesFields_ButKeepsArtist()
        {
            var artist = TestData.Artist();
            var existing = TestData.Artwork(artist, name: "Old");
            _artworks.Add(existing);

            _service.Update(new Artwork
            {
                Id = existing.Id,
                Name = "New",
                Category = ArtworkCategory.Sculpture,
                Description = "A sculpture",
                Year = "2026",
                Status = ArtworkStatus.ForSale,
                Price = 300,
                ArtistId = Guid.NewGuid(),
                ArtistName = "Someone else"
            });

            Assert.Equal("New", existing.Name);
            Assert.Equal(ArtworkCategory.Sculpture, existing.Category);
            Assert.Equal(300, existing.Price);
            Assert.Equal(artist.Id, existing.ArtistId);
            Assert.Equal("Jane Doe", existing.ArtistName);
        }

        [Fact]
        public void Update_ToNotForSale_ResetsPrice()
        {
            var existing = TestData.Artwork(price: 200);
            _artworks.Add(existing);

            _service.Update(new Artwork { Id = existing.Id, Name = "Artwork", Status = ArtworkStatus.NotForSale, Price = 200 });

            Assert.Equal(0, existing.Price);
        }

        [Fact]
        public void Update_UnknownArtwork_ReturnsNull()
        {
            Assert.Null(_service.Update(new Artwork { Id = Guid.NewGuid() }));
        }

        [Fact]
        public void Sell_SetsForSaleAndPrice()
        {
            var artwork = TestData.Artwork(status: ArtworkStatus.NotForSale, price: 0);
            _artworks.Add(artwork);

            var result = _service.Sell(artwork.Id, 250);

            Assert.True(result);
            Assert.Equal(ArtworkStatus.ForSale, artwork.Status);
            Assert.Equal(250, artwork.Price);
            _artworkRepo.Verify(r => r.Update(artwork), Times.Once);
        }

        [Fact]
        public void Sell_UnknownArtwork_ReturnsFalse()
        {
            Assert.False(_service.Sell(Guid.NewGuid(), 100));
        }

        [Fact]
        public void Delete_RemovesArtwork()
        {
            var artwork = TestData.Artwork();
            _artworks.Add(artwork);

            _service.Delete(artwork.Id);

            Assert.Empty(_artworks);
        }

        [Fact]
        public void Delete_UnknownArtwork_DoesNothing()
        {
            _service.Delete(Guid.NewGuid());

            _artworkRepo.Verify(r => r.Delete(It.IsAny<Artwork>()), Times.Never);
        }

        // filter
        private void SeedForFilter()
        {
            var ana = TestData.Artist(name: "Jane", surname: "Doe");
            var ivan = TestData.Artist(email: "john@gmail.com", name: "John", surname: "Hale");
            _artworks.Add(TestData.Artwork(ana, "Sunset", ArtworkCategory.Painting, ArtworkStatus.ForSale));
            _artworks.Add(TestData.Artwork(ana, "Portrait", ArtworkCategory.Drawing, ArtworkStatus.NotForSale, 0));
            _artworks.Add(TestData.Artwork(ivan, "The Thinker", ArtworkCategory.Sculpture, ArtworkStatus.Purchased));
            _artworks.Add(TestData.Artwork(ivan, "Flowers", ArtworkCategory.Painting, ArtworkStatus.Purchased));
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("All", "All")]
        [InlineData("", "")]
        public void Filter_AllOrEmpty_ReturnsEverythingSortedByName(string category, string status)
        {
            SeedForFilter();

            var result = _service.Filter(category, status, null);

            Assert.Equal(new[] { "Flowers", "Portrait", "Sunset", "The Thinker" }, result.Select(a => a.Name));
        }

        [Fact]
        public void Filter_ByCategory()
        {
            SeedForFilter();

            var result = _service.Filter("Painting", "All", null);

            Assert.Equal(2, result.Count);
            Assert.All(result, a => Assert.Equal(ArtworkCategory.Painting, a.Category));
        }

        [Theory]
        [InlineData("ForSale")]
        [InlineData("For-sale")]
        [InlineData("for sale")]
        public void Filter_ByStatus_AcceptsDifferentSpellings(string status)
        {
            SeedForFilter();

            var result = _service.Filter("All", status, null);

            var single = Assert.Single(result);
            Assert.Equal("Sunset", single.Name);
        }

        [Fact]
        public void Filter_ByCategoryAndStatus()
        {
            SeedForFilter();

            var result = _service.Filter("Painting", "Purchased", null);

            Assert.Equal("Flowers", Assert.Single(result).Name);
        }

        [Theory]
        [InlineData("sun", "Sunset")]
        [InlineData("SUN", "Sunset")]
        [InlineData("thinker", "The Thinker")]
        public void Filter_BySearch_MatchesArtworkName(string search, string expected)
        {
            SeedForFilter();

            var result = _service.Filter("All", "All", search);

            Assert.Equal(expected, Assert.Single(result).Name);
        }

        [Fact]
        public void Filter_BySearch_MatchesArtistName()
        {
            SeedForFilter();

            var result = _service.Filter("All", "All", "john");

            Assert.Equal(new[] { "Flowers", "The Thinker" }, result.Select(a => a.Name));
        }

        [Theory]
        [InlineData("Unknown")]
        [InlineData("2")]
        public void Filter_UnknownCategory_IsIgnored(string category)
        {
            SeedForFilter();

            var result = _service.Filter(category, "All", null);

            Assert.Equal(4, result.Count);
        }

        // added after mutation testing

        [Fact]
        public void GetById_And_GetDetails_ReturnTheRightArtwork()
        {
            var first = TestData.Artwork(name: "First");
            var second = TestData.Artwork(name: "Second");
            _artworks.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
            Assert.Same(second, _service.GetDetails(second.Id));
            Assert.Null(_service.GetDetails(Guid.NewGuid()));
        }
    }
}
