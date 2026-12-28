using ArtGallery.Service.Interface;

namespace ArtGallery.IntegrationTests.Database
{
    // the services with real repositories and a real database
    [Collection(IntegrationTestCollection.Name)]
    public class ServiceDatabaseTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public ServiceDatabaseTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        // Checkout
        [Fact]
        public void Checkout_SavesOrderItemsStatusAndCartInOneGo()
        {
            var artist = TestData.Artist();
            var first = TestData.Artwork(artist, ArtworkStatus.ForSale, 100);
            var second = TestData.Artwork(artist, ArtworkStatus.ForSale, 50);
            var notForSale = TestData.Artwork(artist, ArtworkStatus.NotForSale);
            var user = TestData.User();
            user.Cart.Add(first);
            user.Cart.Add(second);
            user.Cart.Add(notForSale);
            _factory.InDb(db => { db.GalleryUsers.Add(user); db.SaveChanges(); });

            var order = _factory.InScope(sp => sp.GetRequiredService<IUserService>()
                .Checkout(user.Id, TestData.Order(null, ShippingMethod.ExpressDelivery)));

            using var db = _factory.CreateDbContext();
            var saved = db.Orders
                .Include(o => o.OrderArtworks)
                .Include(o => o.Artworks)
                .Single(o => o.Id == order.Id);
            Assert.Equal(user.Id, saved.UserId);
            Assert.Equal(25, saved.ShippingPrice);
            Assert.Equal(175, saved.Total);                       // 100 + 50 + 25 shipping
            Assert.Equal(2, saved.OrderArtworks.Count);           // the not-for-sale artwork is skipped
            Assert.Equal(new[] { 50, 100 }, saved.OrderArtworks.Select(i => i.ArtworkPrice).OrderBy(p => p));
            Assert.All(saved.OrderArtworks, i => Assert.Equal("Seed Artist", i.ArtworkArtistName));
            Assert.Equal(2, saved.Artworks.Count);

            var statuses = db.Artworks.AsNoTracking()
                .Where(a => a.Id == first.Id || a.Id == second.Id || a.Id == notForSale.Id)
                .ToDictionary(a => a.Id, a => a.Status);
            Assert.Equal(ArtworkStatus.Purchased, statuses[first.Id]);
            Assert.Equal(ArtworkStatus.Purchased, statuses[second.Id]);
            Assert.Equal(ArtworkStatus.NotForSale, statuses[notForSale.Id]);

            var savedUser = db.GalleryUsers
                .Include(u => u.Cart)
                .Include(u => u.PurchasedArtworks)
                .Single(u => u.Id == user.Id);
            Assert.Empty(savedUser.Cart);
            Assert.Equal(2, savedUser.PurchasedArtworks.Count);
        }

        // Deletion
        [Fact]
        public void DeleteArtistProfile_KeepsTheirArtworksAndEvents_ButUnlinksThem()
        {
            var artist = TestData.Artist();
            var artwork = TestData.Artwork(artist);
            var ev = TestData.Event(artist);
            _factory.InDb(db => { db.AddRange(artwork, ev); db.SaveChanges(); });

            _factory.InScope(sp => sp.GetRequiredService<IArtistService>().DeleteProfile(artist.Email));

            using var db = _factory.CreateDbContext();
            Assert.False(db.Artists.Any(a => a.Id == artist.Id));
            Assert.Null(db.Artworks.AsNoTracking().Single(a => a.Id == artwork.Id).ArtistId);
            Assert.Null(db.Events.AsNoTracking().Single(e => e.Id == ev.Id).ArtistId);
        }

        [Fact]
        public void DeleteEvent_AlsoDeletesItsTickets()
        {
            var ev = TestData.Event(TestData.Artist());
            var user = TestData.User();
            var ticket = TestData.Ticket(ev, user);
            _factory.InDb(db => { db.Tickets.Add(ticket); db.SaveChanges(); });

            _factory.InScope(sp => sp.GetRequiredService<IEventService>().Delete(ev.Id));

            using var db = _factory.CreateDbContext();
            Assert.False(db.Events.Any(e => e.Id == ev.Id));
            Assert.False(db.Tickets.Any(t => t.Id == ticket.Id));
            Assert.True(db.GalleryUsers.Any(u => u.Id == user.Id));   // the user is not affected
        }

        [Fact]
        public void DeleteUserProfile_KeepsOrdersAndTickets_AndLowersFollowerCounts()
        {
            var artist = TestData.Artist(numFollowers: 1);
            var user = TestData.User();
            user.FollowedArtists.Add(artist);
            var order = TestData.Order(user);
            var ticket = TestData.Ticket(TestData.Event(artist), user);
            _factory.InDb(db => { db.AddRange(order, ticket); db.SaveChanges(); });

            _factory.InScope(sp => sp.GetRequiredService<IUserService>().DeleteProfile(user.Email));

            using var db = _factory.CreateDbContext();
            Assert.False(db.GalleryUsers.Any(u => u.Id == user.Id));
            Assert.Null(db.Orders.AsNoTracking().Single(o => o.Id == order.Id).UserId);
            Assert.Null(db.Tickets.AsNoTracking().Single(t => t.Id == ticket.Id).UserId);
            Assert.Equal(0, db.Artists.AsNoTracking().Single(a => a.Id == artist.Id).NumFollowers);
        }

        [Fact]
        public void DeleteArtwork_RemovesItFromCartsAndFavourites()
        {
            var artwork = TestData.Artwork(TestData.Artist());
            var user = TestData.User();
            user.Cart.Add(artwork);
            user.FavoriteArtworks.Add(artwork);
            _factory.InDb(db => { db.GalleryUsers.Add(user); db.SaveChanges(); });

            _factory.InScope(sp => sp.GetRequiredService<IArtworkService>().Delete(artwork.Id));

            using var db = _factory.CreateDbContext();
            var savedUser = db.GalleryUsers.Include(u => u.Cart).Include(u => u.FavoriteArtworks).Single(u => u.Id == user.Id);
            Assert.Empty(savedUser.Cart);
            Assert.Empty(savedUser.FavoriteArtworks);
        }

        // Following
        [Fact]
        public void Follow_IsSavedOnce_AndUnfollowUndoesIt()
        {
            var artist = TestData.Artist();
            var user = TestData.User();
            _factory.InDb(db => { db.AddRange(artist, user); db.SaveChanges(); });

            // each call in its own scope
            _factory.InScope(sp => sp.GetRequiredService<IArtistService>().Follow(user.Email, artist.Id));
            _factory.InScope(sp => sp.GetRequiredService<IArtistService>().Follow(user.Email, artist.Id));

            using (var db = _factory.CreateDbContext())
            {
                Assert.Equal(1, db.Artists.AsNoTracking().Single(a => a.Id == artist.Id).NumFollowers);
                var followed = db.GalleryUsers.Include(u => u.FollowedArtists).Single(u => u.Id == user.Id).FollowedArtists;
                Assert.Equal(artist.Id, Assert.Single(followed).Id);
            }

            _factory.InScope(sp => sp.GetRequiredService<IArtistService>().Unfollow(user.Email, artist.Id));

            using (var db = _factory.CreateDbContext())
            {
                Assert.Equal(0, db.Artists.AsNoTracking().Single(a => a.Id == artist.Id).NumFollowers);
                Assert.Empty(db.GalleryUsers.Include(u => u.FollowedArtists).Single(u => u.Id == user.Id).FollowedArtists);
            }
        }

        // Events
        [Fact]
        public void GetDetails_OfAnExpiredPendingEvent_RejectsItAndSavesThat()
        {
            var ev = TestData.Event(TestData.Artist(), EventStatus.Pending, DateTime.Now.AddDays(-1));
            _factory.InDb(db => { db.Events.Add(ev); db.SaveChanges(); });

            _factory.InScope(sp => sp.GetRequiredService<IEventService>().GetDetails(ev.Id));

            var saved = _factory.InDb(db => db.Events.AsNoTracking().Single(e => e.Id == ev.Id));
            Assert.Equal(EventStatus.Rejected, saved.Status);
            Assert.Equal(Constants.ExpiredEventComment, saved.Comment);
        }

        [Fact]
        public void CreateEvent_LinksTheArtist_AndCalculatesTheEndTime()
        {
            var artist = TestData.Artist();
            _factory.InDb(db => { db.Artists.Add(artist); db.SaveChanges(); });
            var start = DateTime.Now.AddDays(3).Date.AddHours(18);

            var created = _factory.InScope(sp => sp.GetRequiredService<IEventService>().Create(new Event
            {
                Name = "Opening night",
                Description = "Integration test event",
                StartTime = start,
                Duration = TimeSpan.FromHours(3),
                TicketPrice = 10
            }, artist.Email));

            var saved = _factory.InDb(db => db.Events.AsNoTracking().Single(e => e.Id == created.Id));
            Assert.Equal(artist.Id, saved.ArtistId);
            Assert.Equal("Seed Artist", saved.ArtistName);
            Assert.Equal(EventStatus.Pending, saved.Status);
            Assert.Equal(start.AddHours(3), saved.EndTime);
        }

        // Artwork filter
        [Fact]
        public void Filter_CombinesCategoryStatusAndSearch()
        {
            var token = ApiHelpers.UniqueToken();
            var artist = TestData.Artist();
            var match = TestData.Artwork(artist, ArtworkStatus.ForSale, 100, ArtworkCategory.Painting, $"Sunset {token}");
            _factory.InDb(db =>
            {
                db.Artworks.AddRange(
                    match,
                    TestData.Artwork(artist, ArtworkStatus.NotForSale, 0, ArtworkCategory.Painting, $"Sunrise {token}"),
                    TestData.Artwork(artist, ArtworkStatus.ForSale, 100, ArtworkCategory.Photography, $"Beach {token}"));
                db.SaveChanges();
            });

            var result = _factory.InScope(sp => sp.GetRequiredService<IArtworkService>().Filter("Painting", "For sale", token));

            Assert.Equal(match.Id, Assert.Single(result).Id);
        }
    }
}
