using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Implementation;
using ArtGallery.UnitTests.Helpers;

namespace ArtGallery.UnitTests.Services
{
    public class UserServiceTests
    {
        private readonly List<User> _users = new();
        private readonly List<Artwork> _artworks = new();
        private readonly List<Order> _orders = new();
        private readonly Mock<IRepository<User>> _userRepo;
        private readonly Mock<IRepository<Order>> _orderRepo;
        private readonly UserService _service;

        public UserServiceTests()
        {
            _userRepo = RepositoryMock.Create(_users);
            _orderRepo = RepositoryMock.Create(_orders);
            _service = new UserService(_userRepo.Object, RepositoryMock.Create(_artworks).Object, _orderRepo.Object);
        }

        private User AddUser()
        {
            var user = TestData.User();
            _users.Add(user);
            return user;
        }

        private Artwork AddArtwork(ArtworkStatus status = ArtworkStatus.ForSale, int price = 100, Artist artist = null)
        {
            var artwork = TestData.Artwork(artist, status: status, price: price);
            _artworks.Add(artwork);
            return artwork;
        }

        // profile

        [Fact]
        public void Create_WithoutImage_UsesDefaultProfilePicture()
        {
            var created = _service.Create(new User { Name = "John", Surname = "Hale", Email = "john@gmail.com" });

            Assert.Equal(Constants.ProfilePicture, created.ImageURL);
            Assert.Contains(created, _users);
        }

        [Fact]
        public void Update_ChangesNameButNotEmail()
        {
            var user = AddUser();

            _service.Update(new User { Id = user.Id, Name = "Jonathan", Surname = "Holland", Email = "other@gmail.com", ImageURL = "/new.png" });

            Assert.Equal("Jonathan", user.Name);
            Assert.Equal("Holland", user.Surname);
            Assert.Equal("/new.png", user.ImageURL);
            Assert.Equal("user@gmail.com", user.Email);
        }

        [Fact]
        public void Update_UnknownUser_ReturnsNull()
        {
            Assert.Null(_service.Update(new User { Id = Guid.NewGuid() }));
        }

        [Fact]
        public void GetByEmail_FindsUser()
        {
            var user = AddUser();

            Assert.Same(user, _service.GetByEmail("user@gmail.com"));
            Assert.Null(_service.GetByEmail("other@gmail.com"));
            Assert.Null(_service.GetByEmail(null));
        }

        [Fact]
        public void DeleteProfile_DecrementsFollowers_AndUnlinksOrdersAndTickets()
        {
            var user = AddUser();
            var artist = TestData.Artist();
            artist.NumFollowers = 2;
            user.FollowedArtists.Add(artist);
            var order = TestData.Order(user);
            user.Orders.Add(order);
            var ticket = TestData.Ticket(TestData.Event(), user);
            user.Tickets.Add(ticket);
            user.Cart.Add(AddArtwork());
            user.FavoriteArtworks.Add(AddArtwork());
            user.PurchasedArtworks.Add(AddArtwork(ArtworkStatus.Purchased));

            _service.DeleteProfile(user.Email);

            Assert.Equal(1, artist.NumFollowers);
            Assert.Null(order.UserId);
            Assert.Null(ticket.UserId);
            Assert.Empty(user.Cart);
            // added after mutation testing: removing any of the other ".Clear()" calls went unnoticed.
            Assert.Empty(user.Orders);
            Assert.Empty(user.Tickets);
            Assert.Empty(user.FavoriteArtworks);
            Assert.Empty(user.PurchasedArtworks);
            Assert.Empty(user.FollowedArtists);
            Assert.DoesNotContain(user, _users);
        }

        // favorites and cart

        [Fact]
        public void FavoriteArtwork_AddsOnce()
        {
            var user = AddUser();
            var artwork = AddArtwork();

            _service.FavoriteArtwork(user.Email, artwork.Id);
            _service.FavoriteArtwork(user.Email, artwork.Id);

            Assert.Single(user.FavoriteArtworks);
            // added after mutation testing: removing "SaveChanges()" went unnoticed.
            _userRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void UnfavoriteArtwork_Removes()
        {
            var user = AddUser();
            var artwork = AddArtwork();
            user.FavoriteArtworks.Add(artwork);

            _service.UnfavoriteArtwork(user.Email, artwork.Id);

            Assert.Empty(user.FavoriteArtworks);
            // added after mutation testing: removing "SaveChanges()" went unnoticed.
            _userRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void AddToCart_AddsOnce()
        {
            var user = AddUser();
            var artwork = AddArtwork();

            _service.AddToCart(user.Email, artwork.Id);
            _service.AddToCart(user.Email, artwork.Id);

            Assert.Same(artwork, Assert.Single(user.Cart));
            _userRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Fact]
        public void AddToCart_UnknownArtwork_DoesNothing()
        {
            var user = AddUser();

            _service.AddToCart(user.Email, Guid.NewGuid());

            Assert.Empty(user.Cart);
        }

        [Fact]
        public void RemoveFromCart_Removes()
        {
            var user = AddUser();
            var artwork = AddArtwork();
            user.Cart.Add(artwork);

            _service.RemoveFromCart(user.Email, artwork.Id);

            Assert.Empty(user.Cart);
            // added after mutation testing: removing "SaveChanges()" went unnoticed.
            _userRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        // checkout

        [Theory]
        [InlineData(ShippingMethod.Pickup, 0)]
        [InlineData(ShippingMethod.StandardDelivery, 10)]
        [InlineData(ShippingMethod.ExpressDelivery, 25)]
        public void Checkout_CalculatesShippingAndTotalOnTheServer(ShippingMethod method, int shipping)
        {
            var user = AddUser();
            user.Cart.Add(AddArtwork(price: 100));
            user.Cart.Add(AddArtwork(price: 50));

            var order = _service.Checkout(user.Id, new Order { ShippingMethod = method, ShippingPrice = 0, Total = 1 });

            Assert.Equal(shipping, order.ShippingPrice);
            Assert.Equal(150 + shipping, order.Total);
        }

        [Fact]
        public void Checkout_MarksArtworksPurchased_MovesThemToPurchased_AndClearsCart()
        {
            var user = AddUser();
            var artwork = AddArtwork();
            user.Cart.Add(artwork);

            var order = _service.Checkout(user.Id, TestData.Order());

            Assert.Equal(ArtworkStatus.Purchased, artwork.Status);
            Assert.Contains(artwork, user.PurchasedArtworks);
            Assert.Contains(artwork, order.Artworks);
            Assert.Empty(user.Cart);
            Assert.Equal(user.Id, order.UserId);
            Assert.Contains(order, _orders);
        }

        [Fact]
        public void Checkout_SavesASnapshotOfEachArtwork()
        {
            var user = AddUser();
            var artist = TestData.Artist(name: "Jane", surname: "Doe");
            var artwork = AddArtwork(price: 120, artist: artist);
            user.Cart.Add(artwork);

            var order = _service.Checkout(user.Id, TestData.Order());

            var item = Assert.Single(order.OrderArtworks);
            Assert.Equal(artwork.Name, item.ArtworkName);
            Assert.Equal("Jane Doe", item.ArtworkArtistName);
            Assert.Equal(120, item.ArtworkPrice);
        }

        [Fact]
        public void Checkout_SkipsArtworksThatAreNoLongerForSale()
        {
            var user = AddUser();
            var forSale = AddArtwork(price: 100);
            var alreadySold = AddArtwork(ArtworkStatus.Purchased, price: 500);
            user.Cart.Add(forSale);
            user.Cart.Add(alreadySold);

            var order = _service.Checkout(user.Id, TestData.Order(shipping: ShippingMethod.Pickup));

            Assert.Equal(100, order.Total);
            Assert.Single(order.Artworks);
            Assert.DoesNotContain(alreadySold, user.PurchasedArtworks);
            Assert.Empty(user.Cart);
        }

        [Fact]
        public void Checkout_UnknownUser_ReturnsNull()
        {
            Assert.Null(_service.Checkout(Guid.NewGuid(), TestData.Order()));
            _orderRepo.Verify(r => r.Insert(It.IsAny<Order>()), Times.Never);
        }

        // added after mutation testing

        [Fact]
        public void GetAll_ReturnsEveryUser()
        {
            _users.Add(TestData.User());
            _users.Add(TestData.User("lucy@gmail.com"));

            Assert.Equal(2, _service.GetAll().Count);
        }

        [Fact]
        public void LookupsById_ReturnTheRightUser()
        {
            var first = TestData.User();
            var second = TestData.User("lucy@gmail.com");
            _users.AddRange(new[] { first, second });

            Assert.Same(second, _service.GetById(second.Id));
            Assert.Same(second, _service.GetDetails(second.Id));
            Assert.Same(second, _service.GetWithCart(second.Id));
            Assert.Same(second, _service.GetWithFavorites(second.Id));
        }

        [Fact]
        public void Create_WithImage_KeepsImage()
        {
            var created = _service.Create(new User { Name = "John", Surname = "Hale", Email = "john@gmail.com", ImageURL = "/me.png" });

            Assert.Equal("/me.png", created.ImageURL);
        }

        [Fact]
        public void Update_WithoutImage_UsesDefaultProfilePicture()
        {
            var user = AddUser();

            _service.Update(new User { Id = user.Id, Name = "John", Surname = "Doe", ImageURL = "" });

            Assert.Equal(Constants.ProfilePicture, user.ImageURL);
        }

        [Fact]
        public void DeleteProfile_UnknownEmail_DoesNothing()
        {
            AddUser();

            _service.DeleteProfile("unknown@gmail.com");

            Assert.Single(_users);
            _userRepo.Verify(r => r.Delete(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public void FavoriteArtwork_UnknownArtwork_DoesNothing()
        {
            var user = AddUser();

            _service.FavoriteArtwork(user.Email, Guid.NewGuid());

            Assert.Empty(user.FavoriteArtworks);
            _userRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void UnfavoriteArtwork_NotAFavorite_DoesNothing()
        {
            var user = AddUser();
            user.FavoriteArtworks.Add(AddArtwork());

            _service.UnfavoriteArtwork(user.Email, Guid.NewGuid());

            Assert.Single(user.FavoriteArtworks);
            _userRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void RemoveFromCart_NotInCart_DoesNothing()
        {
            var user = AddUser();
            user.Cart.Add(AddArtwork());

            _service.RemoveFromCart(user.Email, Guid.NewGuid());

            Assert.Single(user.Cart);
            _userRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void Checkout_UsesTheArtistsCurrentName()
        {
            var user = AddUser();
            var artist = TestData.Artist(name: "Jane", surname: "Doe");
            var artwork = AddArtwork(artist: artist);
            artwork.ArtistName = "Old Name";
            user.Cart.Add(artwork);

            var order = _service.Checkout(user.Id, TestData.Order());

            Assert.Equal("Jane Doe", Assert.Single(order.OrderArtworks).ArtworkArtistName);
        }

        [Theory]
        [InlineData("Stored Name", "Stored Name")]
        [InlineData(null, "Unknown Artist")]
        public void Checkout_ArtworkWithoutArtist_UsesTheStoredNameOrUnknown(string storedName, string expected)
        {
            var user = AddUser();
            var artwork = AddArtwork();      // no artist
            artwork.ArtistName = storedName;
            user.Cart.Add(artwork);

            var order = _service.Checkout(user.Id, TestData.Order());

            Assert.Equal(expected, Assert.Single(order.OrderArtworks).ArtworkArtistName);
        }
    }
}
