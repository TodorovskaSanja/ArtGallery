using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;

namespace ArtGallery.UnitTests.Web.Api
{
    public class ArtworksApiControllerTests
    {
        private readonly Mock<IArtworkService> _artworkService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly ArtworksApiController _controller;
        private readonly Artist _artist = TestData.Artist("artist@gmail.com");

        public ArtworksApiControllerTests()
        {
            _controller = new ArtworksApiController(_artworkService.Object, _artistService.Object);
            _artistService.Setup(s => s.GetByEmail(_artist.Email)).Returns(_artist);
        }

        private void LogInAsArtist() => Setup(_controller, UserWith(_artist.Email, "Artist"));

        private static SaveArtworkDto ValidDto(ArtworkStatus status = ArtworkStatus.NotForSale, int price = 0) => new()
        {
            Name = "Sunset",
            Category = ArtworkCategory.Painting,
            Description = "Oil",
            Year = "2025",
            Status = status,
            Price = price
        };

        [Fact]
        public void Get_Existing_ReturnsDto()
        {
            Setup(_controller);
            var artwork = TestData.Artwork(_artist, "Sunset");
            _artworkService.Setup(s => s.GetDetails(artwork.Id)).Returns(artwork);

            var result = _controller.Get(artwork.Id);

            Assert.Equal("Sunset", result?.Value?.Name);
            Assert.Equal(_artist.Id, result?.Value?.ArtistId);
        }

        [Fact]
        public void Get_Missing_Returns404()
        {
            Setup(_controller);

            var result = _controller.Get(Guid.NewGuid());

            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public void GetAll_PassesFiltersToService()
        {
            Setup(_controller);
            _artworkService.Setup(s => s.Filter("Painting", "ForSale", "sun"))
                .Returns(new List<Artwork> { TestData.Artwork(_artist) });

            var result = _controller.GetAll(ArtworkCategory.Painting, ArtworkStatus.ForSale, "sun");

            Assert.Single(result.Value);
        }

        [Fact]
        public void Create_Valid_Returns201WithArtwork()
        {
            LogInAsArtist();
            _artworkService.Setup(s => s.Create(It.IsAny<Artwork>(), _artist.Email))
                .Returns((Artwork a, string email) => { a.Id = Guid.NewGuid(); a.ArtistId = _artist.Id; return a; });

            var result = _controller.Create(ValidDto());

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal(nameof(ArtworksApiController.Get), created.ActionName);
            Assert.Equal("Sunset", Assert.IsType<ArtworkDto>(created.Value).Name);
        }

        [Fact]
        public void Create_WithStatusPurchased_Returns400()
        {
            LogInAsArtist();

            var result = _controller.Create(ValidDto(ArtworkStatus.Purchased, 100));

            Assert.Equal(400, StatusOf(result));
            _artworkService.Verify(s => s.Create(It.IsAny<Artwork>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Create_ForSaleWithoutPrice_Returns400()
        {
            LogInAsArtist();

            var result = _controller.Create(ValidDto(ArtworkStatus.ForSale, 0));

            Assert.Equal(400, StatusOf(result));
        }

        [Fact]
        public void Create_WithoutArtistProfile_Returns400()
        {
            LogInAsArtist();
            _artworkService.Setup(s => s.Create(It.IsAny<Artwork>(), It.IsAny<string>())).Returns((Artwork)null);

            var result = _controller.Create(ValidDto());

            Assert.Equal(400, StatusOf(result));
        }

        [Fact]
        public void Update_OwnArtwork_Returns204()
        {
            LogInAsArtist();
            var artwork = TestData.Artwork(_artist, status: ArtworkStatus.NotForSale);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            var result = _controller.Update(artwork.Id, ValidDto());

            Assert.IsType<NoContentResult>(result);
            _artworkService.Verify(s => s.Update(It.Is<Artwork>(a => a.Id == artwork.Id && a.Name == "Sunset")), Times.Once);
        }

        [Fact]
        public void Update_SomeoneElsesArtwork_Returns403()
        {
            LogInAsArtist();
            var otherArtwork = TestData.Artwork(TestData.Artist("other@gmail.com"));
            _artworkService.Setup(s => s.GetById(otherArtwork.Id)).Returns(otherArtwork);

            var result = _controller.Update(otherArtwork.Id, ValidDto());

            Assert.IsType<ForbidResult>(result);
            _artworkService.Verify(s => s.Update(It.IsAny<Artwork>()), Times.Never);
        }

        [Fact]
        public void Update_PurchasedArtwork_Returns409()
        {
            LogInAsArtist();
            var artwork = TestData.Artwork(_artist, status: ArtworkStatus.Purchased);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            var result = _controller.Update(artwork.Id, ValidDto());

            Assert.Equal(409, StatusOf(result));
        }

        [Fact]
        public void Update_Missing_Returns404()
        {
            LogInAsArtist();

            Assert.IsType<NotFoundResult>(_controller.Update(Guid.NewGuid(), ValidDto()));
        }

        [Fact]
        public void Delete_AdminCanDeleteAnyArtwork()
        {
            Setup(_controller, UserWith("admin@gmail.com", "Admin"));
            var artwork = TestData.Artwork(TestData.Artist("other@gmail.com"));
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            var result = _controller.Delete(artwork.Id);

            Assert.IsType<NoContentResult>(result);
            _artworkService.Verify(s => s.Delete(artwork.Id), Times.Once);
        }

        [Fact]
        public void Delete_ArtistCannotDeleteSomeoneElsesArtwork()
        {
            LogInAsArtist();
            var artwork = TestData.Artwork(TestData.Artist("other@gmail.com"));
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            Assert.IsType<ForbidResult>(_controller.Delete(artwork.Id));
            _artworkService.Verify(s => s.Delete(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public void Sell_OwnArtwork_Returns204()
        {
            LogInAsArtist();
            var artwork = TestData.Artwork(_artist, status: ArtworkStatus.NotForSale);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            var result = _controller.Sell(artwork.Id, new SellArtworkDto { Price = 200 });

            Assert.IsType<NoContentResult>(result);
            _artworkService.Verify(s => s.Sell(artwork.Id, 200), Times.Once);
        }

        [Fact]
        public void Sell_PurchasedArtwork_Returns409()
        {
            LogInAsArtist();
            var artwork = TestData.Artwork(_artist, status: ArtworkStatus.Purchased);
            _artworkService.Setup(s => s.GetById(artwork.Id)).Returns(artwork);

            Assert.Equal(409, StatusOf(_controller.Sell(artwork.Id, new SellArtworkDto { Price = 200 })));
        }
    }
}
