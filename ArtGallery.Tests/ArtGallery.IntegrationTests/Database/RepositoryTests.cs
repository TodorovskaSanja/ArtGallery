using ArtGallery.Repository.Interface;

namespace ArtGallery.IntegrationTests.Database
{
    // generic repository against a real SQL server db
    [Collection(IntegrationTestCollection.Name)]
    public class RepositoryTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public RepositoryTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public void Insert_GeneratesAnId_AndSavesTheEntity()
        {
            var artist = TestData.Artist();

            _factory.InScope(sp => sp.GetRequiredService<IRepository<Artist>>().Insert(artist));

            Assert.NotEqual(Guid.Empty, artist.Id);
            var saved = _factory.InDb(db => db.Artists.AsNoTracking().SingleOrDefault(a => a.Id == artist.Id));
            Assert.NotNull(saved);
            Assert.Equal(artist.Email, saved.Email);
        }

        [Fact]
        public void Enums_AreStoredAsText()
        {
            var artist = TestData.Artist();
            var artwork = TestData.Artwork(artist, ArtworkStatus.ForSale, 250, ArtworkCategory.Sculpture);
            _factory.InDb(db => { db.Artworks.Add(artwork); db.SaveChanges(); });

            var status = _factory.InDb(db => db.Database
                .SqlQuery<string>($"SELECT [Status] AS [Value] FROM [Artworks] WHERE [Id] = {artwork.Id}")
                .Single());
            var category = _factory.InDb(db => db.Database
                .SqlQuery<string>($"SELECT [Category] AS [Value] FROM [Artworks] WHERE [Id] = {artwork.Id}")
                .Single());

            Assert.Equal("ForSale", status);
            Assert.Equal("Sculpture", category);
        }

        [Fact]
        public void GetAll_WithPredicateIncludeAndOrderBy_RunsAsOneQuery()
        {
            var artist = TestData.Artist();
            _factory.InDb(db =>
            {
                db.Artworks.AddRange(
                    TestData.Artwork(artist, name: "B second"),
                    TestData.Artwork(artist, name: "A first"),
                    TestData.Artwork(TestData.Artist(), name: "A someone else's"));
                db.SaveChanges();
            });

            var artworks = _factory.InScope(sp => sp.GetRequiredService<IRepository<Artwork>>().GetAll(
                predicate: a => a.ArtistId == artist.Id,
                include: q => q.Include(a => a.Artist),
                orderBy: q => q.OrderBy(a => a.Name)).ToList());

            Assert.Equal(new[] { "A first", "B second" }, artworks.Select(a => a.Name));
            Assert.All(artworks, a => Assert.Equal(artist.Email, a.Artist?.Email));
        }

        [Fact]
        public void Update_DetachedEntity_SavesTheChanges()
        {
            var artist = TestData.Artist();
            _factory.InDb(db => { db.Artists.Add(artist); db.SaveChanges(); });

            var changed = new Artist
            {
                Id = artist.Id,
                Name = "Changed",
                Surname = artist.Surname,
                Email = artist.Email,
                Biography = "New biography",
                ImageURL = artist.ImageURL,
                NumFollowers = artist.NumFollowers
            };
            _factory.InScope(sp => sp.GetRequiredService<IRepository<Artist>>().Update(changed));

            var saved = _factory.InDb(db => db.Artists.AsNoTracking().Single(a => a.Id == artist.Id));
            Assert.Equal("Changed", saved.Name);
            Assert.Equal("New biography", saved.Biography);
        }

        [Fact]
        public void Delete_RemovesTheEntity()
        {
            var artist = TestData.Artist();
            _factory.InDb(db => { db.Artists.Add(artist); db.SaveChanges(); });

            _factory.InScope(sp =>
            {
                var repository = sp.GetRequiredService<IRepository<Artist>>();
                repository.Delete(repository.GetById(artist.Id));
            });

            Assert.False(_factory.InDb(db => db.Artists.Any(a => a.Id == artist.Id)));
        }
    }
}
