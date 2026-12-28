using System.Net;
using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class ArtistProfileTests : UiTestBase
    {
        public ArtistProfileTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Visitor_SeesTheArtistsProfile_WithTheirArtworks()
        {
            var artist = await Api.RegisterArtistAsync("Jane", "Doe");
            var first = await Api.CreateArtworkAsync(artist);
            var second = await Api.CreateArtworkAsync(artist, status: ArtworkStatus.NotForSale);

            var profile = Page<ArtistProfilePage>().Open(artist.ProfileId);

            Assert.Equal("Jane Doe", profile.FullName);
            Assert.Equal(2, profile.ArtworksCount);
            Assert.True(profile.PageContains(first.Name));
            Assert.True(profile.PageContains(second.Name));
            Assert.True(profile.PageContains("An artist created by the UI tests"));
            Assert.False(profile.ShowsFollowButton);    // only logged-in art lovers can follow
            Assert.False(profile.ShowsEditButtons);     // only the artist can edit
        }

        [Fact]
        public async Task User_FollowsAndUnfollowsAnArtist()
        {
            var artist = await Api.RegisterArtistAsync();
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            var profile = Page<ArtistProfilePage>().Open(artist.ProfileId);
            Assert.Equal(0, profile.FollowersCount);
            profile.Follow();
            Assert.Equal(1, profile.FollowersCount);

            // The artist shows up on the user's own profile
            Assert.Equal("Following (1)", Page<UserProfilePage>().Open(user.ProfileId).FollowingHeading);

            profile = Page<ArtistProfilePage>().Open(artist.ProfileId);
            profile.Unfollow();
            Assert.Equal(0, profile.FollowersCount);
            Assert.Equal(0, (await Api.GetArtistAsync(artist.ProfileId)).NumFollowers);
        }

        [Fact]
        public async Task Artist_EditsTheirProfile()
        {
            var artist = await Api.RegisterArtistAsync();
            LogInAs(artist);

            new NavBar(Driver).OpenProfile();
            Page<ArtistProfilePage>().ClickEditProfile();
            Page<EditProfilePage>().Change("John", "Hale", "A great painter").Save();

            var profile = Page<ArtistProfilePage>();
            Assert.Equal("John Hale", profile.FullName);
            Assert.True(profile.PageContains("A great painter"));
        }

        [Fact]
        public async Task Artist_DeletesTheirProfile_AndCanNoLongerLogIn()
        {
            var artist = await Api.RegisterArtistAsync();
            LogInAs(artist);

            new NavBar(Driver).OpenProfile();
            Page<ArtistProfilePage>().ClickDeleteProfile();
            var delete = Page<DeleteConfirmationPage>();
            Assert.Equal("Delete account", delete.PageHeading);
            delete.Confirm();

            Driver.Wait().Until(d => new NavBar(d).ShowsLoginLink);   // logged out
            var login = Page<LoginPage>().Open();
            login.LogIn(artist.Email, artist.Password);
            Assert.Contains("Invalid login attempt.", login.ErrorSummary);
            Assert.Equal(HttpStatusCode.NotFound, await Api.StatusOfAsync($"api/artists/{artist.ProfileId}"));
        }
    }
}
