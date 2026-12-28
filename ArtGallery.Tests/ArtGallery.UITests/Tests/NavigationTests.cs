using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class NavigationTests : UiTestBase
    {
        public NavigationTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public void HomePage_ShowsTheGalleryNameAndMenu()
        {
            Driver.Navigate().GoToUrl(App.BaseUrl + "/");

            Assert.Contains("Gallart", Driver.Title);
            Assert.True(Page<ArtworksPage>().NavBar.ShowsLoginLink);
        }

        [Theory]
        [InlineData("Artworks", "/Artworks")]
        [InlineData("Events", "/Events")]
        [InlineData("Artists", "/Artists")]
        public void MenuLinks_OpenTheirPage(string menuItem, string expectedPath)
        {
            Driver.Navigate().GoToUrl(App.BaseUrl + "/");

            new NavBar(Driver).ClickMenu(menuItem);

            Driver.WaitForUrlContaining(expectedPath);
            Assert.Contains(menuItem, Driver.Title);
        }

        [Fact]
        public void ProtectedPage_SendsAnonymousVisitorsToTheLoginPage()
        {
            Driver.Navigate().GoToUrl(App.BaseUrl + "/Artworks/Create");

            Driver.WaitForUrlContaining("/Account/Login");
            Assert.Contains("ReturnUrl", Driver.Url);
            Assert.Equal("Log in", Page<LoginPage>().Heading("h2"));
        }
    }
}
