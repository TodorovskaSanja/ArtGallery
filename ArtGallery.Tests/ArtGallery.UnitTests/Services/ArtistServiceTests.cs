using ArtGallery.Domain.Common;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class ArtistServiceTests
    {
        private readonly List<Artist> _artists = new();
        private readonly List<User> _users = new();
        private readonly Mock<IRepository<Artist>> _artistRepo;
        private readonly Mock<IRepository<User>> _userRepo;
        private readonly ArtistService _service;

        public ArtistServiceTests()
        {
            _artistRepo = RepositoryMock.Create(_artists);
            _userRepo = RepositoryMock.Create(_users);
            _service = new ArtistService(_artistRepo.Object, _userRepo.Object);
        }

        [Fact]
        public void GetAllWithCounts_CountsArtworksAndEvents()
        {
            var first = new Artist { Id = Guid.NewGuid(), Name = "First" };
            first.Artworks.Add(new Artwork());
            first.Artworks.Add(new Artwork());
            first.Events.Add(new Event());
            var second = new Artist { Id = Guid.NewGuid(), Name = "Second" };
            _artists.AddRange(new[] { first, second });

            var result = _service.GetAllWithCounts();

            Assert.Equal(2, result.Count);
            var firstItem = result.Single(i => i.Artist.Id == first.Id);
            Assert.Equal(2, firstItem.ArtworkCount);
            Assert.Equal(1, firstItem.EventCount);
            var secondItem = result.Single(i => i.Artist.Id == second.Id);
            Assert.Equal(0, secondItem.ArtworkCount);
            Assert.Equal(0, secondItem.EventCount);
        }

        [Fact]
        public void Create_WithoutImage_UsesDefaultProfilePictureAndZeroFollowers()
        {
            var artist = new Artist { Name = "Jane", Email = "jane@gmail.com", Biography = "Bio", NumFollowers = 50 };

            var created = _service.Create(artist);

            Assert.Equal(Constants.ProfilePicture, created.ImageURL);
            Assert.Equal(0, created.NumFollowers);
            Assert.NotEqual(Guid.Empty, created.Id);
            _artistRepo.Verify(r => r.Insert(artist), Times.Once);
        }

        [Fact]
        public void Create_WithImage_KeepsImage()
        {
            var created = _service.Create(new Artist { Name = "Jane", Email = "jane@gmail.com", Biography = "Bio", ImageURL = "/me.png" });

            Assert.Equal("/me.png", created.ImageURL);
        }

        [Fact]
        public void Update_ChangesEditableFields_ButKeepsEmailAndFollowers()
        {
            var existing = TestData.Artist(email: "jane@gmail.com");
            existing.NumFollowers = 7;
            _artists.Add(existing);

            var result = _service.Update(new Artist
            {
                Id = existing.Id,
                Name = "Anna",
                Surname = "Hale",
                Biography = "New bio",
                Email = "notjane@gmail.com",
                NumFollowers = 1000,
                ImageURL = ""
            });

            Assert.Same(existing, result);
            Assert.Equal("Anna", existing.Name);
            Assert.Equal("New bio", existing.Biography);
            Assert.Equal("jane@gmail.com", existing.Email);
            Assert.Equal(7, existing.NumFollowers);
            Assert.Equal(Constants.ProfilePicture, existing.ImageURL);
        }

        [Fact]
        public void Update_UnknownArtist_ReturnsNull()
        {
            Assert.Null(_service.Update(new Artist { Id = Guid.NewGuid(), Name = "Jane" }));
            _artistRepo.Verify(r => r.Update(It.IsAny<Artist>()), Times.Never);
        }

        [Fact]
        public void GetByEmail_EmptyEmail_ReturnsNull()
        {
            Assert.Null(_service.GetByEmail(""));
            Assert.Null(_service.GetByEmail(null));
        }

        [Fact]
        public void DeleteProfile_UnlinksArtworksAndEvents_AndDeletesArtist()
        {
            var artist = TestData.Artist();
            var artwork = TestData.Artwork(artist);
            var ev = TestData.Event(artist);
            _artists.Add(artist);

            _service.DeleteProfile(artist.Email);

            Assert.Null(artwork.ArtistId);
            Assert.Null(ev.ArtistId);
            Assert.DoesNotContain(artist, _artists);
        }

        [Fact]
        public void DeleteProfile_UnknownEmail_DoesNothing()
        {
            _service.DeleteProfile("unknown@gmail.com");

            _artistRepo.Verify(r => r.Delete(It.IsAny<Artist>()), Times.Never);
        }

        [Fact]
        public void Follow_AddsArtistAndIncrementsFollowers()
        {
            var artist = TestData.Artist();
            var user = TestData.User();
            _artists.Add(artist);
            _users.Add(user);

            _service.Follow(user.Email, artist.Id);

            Assert.Contains(artist, user.FollowedArtists);
            Assert.Equal(1, artist.NumFollowers);
            _artistRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void Follow_Twice_CountsOnlyOnce()
        {
            var artist = TestData.Artist();
            var user = TestData.User();
            _artists.Add(artist);
            _users.Add(user);

            _service.Follow(user.Email, artist.Id);
            _service.Follow(user.Email, artist.Id);

            Assert.Single(user.FollowedArtists);
            Assert.Equal(1, artist.NumFollowers);
        }

        [Fact]
        public void Follow_UnknownUser_DoesNothing()
        {
            var artist = TestData.Artist();
            _artists.Add(artist);

            _service.Follow("unknown@gmail.com", artist.Id);

            Assert.Equal(0, artist.NumFollowers);
            _artistRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void Unfollow_RemovesArtistAndDecrementsFollowers()
        {
            var artist = TestData.Artist();
            artist.NumFollowers = 3;
            var user = TestData.User();
            user.FollowedArtists.Add(artist);
            _artists.Add(artist);
            _users.Add(user);

            _service.Unfollow(user.Email, artist.Id);

            Assert.Empty(user.FollowedArtists);
            Assert.Equal(2, artist.NumFollowers);
            // added after mutation testing: removing "_artistRepository.SaveChanges()" went unnoticed
            _artistRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void Unfollow_NeverGoesBelowZeroFollowers()
        {
            var artist = TestData.Artist();
            artist.NumFollowers = 0;
            var user = TestData.User();
            user.FollowedArtists.Add(artist);
            _artists.Add(artist);
            _users.Add(user);

            _service.Unfollow(user.Email, artist.Id);

            Assert.Equal(0, artist.NumFollowers);
        }

        [Fact]
        public void Unfollow_ArtistNotFollowed_DoesNothing()
        {
            var artist = TestData.Artist();
            artist.NumFollowers = 5;
            var user = TestData.User();
            _artists.Add(artist);
            _users.Add(user);

            _service.Unfollow(user.Email, artist.Id);

            Assert.Equal(5, artist.NumFollowers);
            _artistRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        // added after mutation testing

        [Fact]
        public void GetById_And_GetDetails_ReturnTheRightArtist()
        {
            var first = TestData.Artist("first@gmail.com");
            var second = TestData.Artist("second@gmail.com");
            _artists.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
            Assert.Same(second, _service.GetDetails(second.Id));
            Assert.Null(_service.GetDetails(Guid.NewGuid()));
        }

        [Fact]
        public void Update_WithImage_KeepsTheNewImage()
        {
            var existing = TestData.Artist();
            _artists.Add(existing);

            _service.Update(new Artist { Id = existing.Id, Name = "Jane", Surname = "Doe", Biography = "Bio", ImageURL = "/new.png" });

            Assert.Equal("/new.png", existing.ImageURL);
        }

        [Fact]
        public void Unfollow_UnknownUser_DoesNothing()
        {
            var artist = TestData.Artist();
            artist.NumFollowers = 4;
            _artists.Add(artist);

            _service.Unfollow("unknown@gmail.com", artist.Id);

            Assert.Equal(4, artist.NumFollowers);
            _artistRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void Unfollow_ArtistThatNoLongerExists_DoesNothing()
        {
            var deletedArtist = TestData.Artist();
            var user = TestData.User();
            user.FollowedArtists.Add(deletedArtist);
            _users.Add(user);

            _service.Unfollow(user.Email, deletedArtist.Id);

            Assert.Single(user.FollowedArtists);
            _artistRepo.Verify(r => r.SaveChanges(), Times.Never);
        }
    }
}
