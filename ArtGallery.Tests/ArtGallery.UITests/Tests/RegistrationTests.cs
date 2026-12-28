using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    // the two-step registration - account type dialog -> email and password -> profile
    [Collection(UiTestCollection.Name)]
    public class RegistrationTests : UiTestBase
    {
        public RegistrationTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public void RegisterAsArtLover_ThroughTheDialog_CreatesTheAccount()
        {
            var email = ApiSeeder.UniqueEmail("user");
            Driver.Navigate().GoToUrl(App.BaseUrl + "/");

            new NavBar(Driver).Register(asArtist: false);
            Driver.WaitForUrlContaining("/Account/Register?id=1");
            Page<RegisterPage>().Fill(email, UiTestApp.DefaultPassword);
            Driver.WaitForUrlContaining("/Users/Create");
            Page<CreateProfilePage>().Fill("Jane", "Doe");

            Driver.WaitForUrlContaining("/Users/Details/");
            Assert.Equal("Jane Doe", Page<ArtworksPage>().Heading("h1"));
            Assert.True(new NavBar(Driver).ShowsUserIcons);
        }

        [Fact]
        public void RegisterAsArtist_ThroughTheDialog_CreatesTheArtistProfile()
        {
            var email = ApiSeeder.UniqueEmail("artist");
            Driver.Navigate().GoToUrl(App.BaseUrl + "/");

            new NavBar(Driver).Register(asArtist: true);
            Driver.WaitForUrlContaining("/Account/Register?id=2");
            Page<RegisterPage>().Fill(email, UiTestApp.DefaultPassword);
            Driver.WaitForUrlContaining("/Artists/Create");
            Page<CreateProfilePage>().Fill("Jonathan", "Hale", "Famous sculptor");

            Driver.WaitForUrlContaining("/Artists/Details/");
            Assert.Equal("Jonathan Hale", Page<ArtworksPage>().Heading("h1"));

            // artist can add artworks - the button is on the artworks page
            Assert.True(Page<ArtworksPage>().Open().ShowsAddToCollectionButton);
        }

        [Fact]
        public void Register_WithPasswordsThatDontMatch_ShowsAnError()
        {
            var page = Page<RegisterPage>().Open(asArtist: false);

            page.Fill(ApiSeeder.UniqueEmail("mismatch"), "Password1*", "Password2*");

            Assert.Contains("do not match", page.Errors);
            Assert.Contains("/Account/Register", Driver.Url);
        }

        [Fact]
        public void Register_WithAWeakPassword_ShowsThePasswordRules()
        {
            var page = Page<RegisterPage>().Open(asArtist: false);

            page.Fill(ApiSeeder.UniqueEmail("weak"), "Password1");  // no symbol

            Assert.Contains("non alphanumeric", page.Errors);
        }

        [Fact]
        public async Task Register_WithAnEmailThatExists_ShowsAnError()
        {
            var existing = await Api.RegisterUserAsync();
            var page = Page<RegisterPage>().Open(asArtist: false);

            page.Fill(existing.Email, UiTestApp.DefaultPassword);

            Assert.Contains("is already taken", page.Errors);
        }
    }
}
