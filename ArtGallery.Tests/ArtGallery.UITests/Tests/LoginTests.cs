using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class LoginTests : UiTestBase
    {
        public LoginTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Login_WithCorrectDetails_ShowsTheUsersMenu()
        {
            var user = await Api.RegisterUserAsync();

            Page<LoginPage>().Open().LogIn(user.Email, user.Password);

            var nav = new NavBar(Driver);
            Driver.Wait().Until(_ => nav.IsLoggedIn);
            Assert.True(nav.ShowsUserIcons);    // cart, favorites and tickets icons
            Assert.False(nav.ShowsLoginLink);
        }

        [Fact]
        public void Login_AsAdmin_Works()
        {
            LogInAsAdmin();

            Assert.True(new NavBar(Driver).IsLoggedIn);
            Assert.False(new NavBar(Driver).ShowsUserIcons);    // admins have no cart
        }

        [Fact]
        public async Task Login_WithAWrongPassword_ShowsAnError()
        {
            var user = await Api.RegisterUserAsync();
            var page = Page<LoginPage>().Open();

            page.LogIn(user.Email, "Incorrect1!");

            Assert.Contains("Invalid login attempt.", page.ErrorSummary);
            Assert.False(new NavBar(Driver).IsLoggedIn);
        }

        [Fact]
        public void Login_WithEmptyFields_ShowsValidationMessages_WithoutSubmitting()
        {
            var page = Page<LoginPage>().Open();

            page.LogIn("", "");

            Assert.Equal("The Email field is required.", page.FieldError("Email"));
            Assert.Equal("The Password field is required.", page.FieldError("Password"));
            Assert.Contains("/Account/Login", Driver.Url);
        }

        [Fact]
        public void Login_WithAnInvalidEmail_ShowsAValidationMessage()
        {
            var page = Page<LoginPage>().Open();

            page.LogIn("not-an-email", "Password1*");

            Assert.Contains("not a valid e-mail address", page.FieldError("Email"));
        }

        [Fact]
        public async Task Logout_ShowsTheLoginLinkAgain()
        {
            LogInAs(await Api.RegisterUserAsync());

            new NavBar(Driver).ClickLogOut();

            Driver.Wait().Until(d => new NavBar(d).ShowsLoginLink);
            Assert.False(new NavBar(Driver).IsLoggedIn);
        }
    }
}
