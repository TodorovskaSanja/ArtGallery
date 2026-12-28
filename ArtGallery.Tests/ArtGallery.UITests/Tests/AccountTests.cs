using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    // An art lover's own account: profile, deleting it, changing the password
    [Collection(UiTestCollection.Name)]
    public class AccountTests : UiTestBase
    {
        private const string NewPassword = "NewPassword2!";

        public AccountTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task User_EditsTheirProfile()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            new NavBar(Driver).OpenProfile();
            Page<UserProfilePage>().ClickEditProfile();
            Page<EditProfilePage>().Change("Ana", "Petrova").Save();

            Assert.Equal("Ana Petrova", Page<UserProfilePage>().FullName);
        }

        [Fact]
        public async Task User_DeletesTheirAccount_AndCanNoLongerLogIn()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            new NavBar(Driver).OpenProfile();
            Page<UserProfilePage>().ClickDeleteProfile();
            var delete = Page<DeleteConfirmationPage>();
            Assert.Equal("Delete account", delete.PageHeading);
            delete.Confirm();

            Driver.Wait().Until(d => new NavBar(d).ShowsLoginLink);   // logged out
            var login = Page<LoginPage>().Open();
            login.LogIn(user.Email, user.Password);
            Assert.Contains("Invalid login attempt.", login.ErrorSummary);
        }

        [Fact]
        public async Task User_ChangesTheirPassword_AndLogsInWithTheNewOne()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            OpenChangePasswordPage(user).Fill(user.Password, NewPassword);
            Driver.WaitForUrlContaining("/Users/Details/");     // back on the profile after saving

            new NavBar(Driver).ClickLogOut();
            Driver.Wait().Until(d => new NavBar(d).ShowsLoginLink);

            // The old password no longer works
            var login = Page<LoginPage>().Open();
            login.LogIn(user.Email, user.Password);
            Assert.Contains("Invalid login attempt.", login.ErrorSummary);

            // The new one works
            LogInAs(user.Email, NewPassword);
            Assert.True(new NavBar(Driver).IsLoggedIn);
        }

        [Fact]
        public async Task ChangePassword_WithTheWrongCurrentPassword_ShowsAnError()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            var page = OpenChangePasswordPage(user);
            page.Fill("Wrong123!", NewPassword);

            Assert.Contains("Incorrect password", page.Errors);
            Assert.Contains("/Manage/ChangePassword", Driver.Url);
        }

        [Fact]
        public async Task ChangePassword_WithPasswordsThatDontMatch_ShowsAnError()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            var page = OpenChangePasswordPage(user);
            page.Fill(user.Password, NewPassword, "Different2!");

            Assert.Contains("do not match", page.Errors);
        }

        // Profile -> Edit profile -> "Change password"
        private ChangePasswordPage OpenChangePasswordPage(TestAccount user)
        {
            Page<UserProfilePage>().Open(user.ProfileId).ClickEditProfile();
            Page<EditProfilePage>().ClickChangePassword();
            return Page<ChangePasswordPage>();
        }
    }
}
