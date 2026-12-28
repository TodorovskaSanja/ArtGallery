namespace ArtGallery.UITests.Pages
{
    // /Users/Details/{id} - an art lover's profile
    public class UserProfilePage : BasePage
    {
        public UserProfilePage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public UserProfilePage Open(Guid userId)
        {
            GoTo($"/Users/Details/{userId}");
            Driver.WaitForVisible(By.CssSelector("h1.display-3"));
            return this;
        }

        public string FullName => Heading("h1.display-3");

        // "Following (1)"
        public string FollowingHeading => Driver.WaitForVisible(By.XPath("//h3[starts-with(normalize-space(),'Following')]")).Text.Trim();

        public void ClickEditProfile()
        {
            Driver.WaitAndClick(By.XPath("//button[normalize-space()='Edit profile']"));
            Driver.WaitForUrlContaining("/Users/Edit/");
        }

        public void ClickDeleteProfile()
        {
            Driver.WaitAndClick(By.XPath("//button[normalize-space()='Delete profile']"));
            Driver.WaitForUrlContaining("/Users/Delete/");
        }

        // "Orders" tile at the bottom of the profile
        public void OpenOrders()
        {
            Driver.WaitAndClick(By.CssSelector("a[href^='/Orders/Index/']"));
            Driver.WaitForUrlContaining("/Orders/Index/");
        }
    }

    // /Artists/Details/{id} - an artist's profile
    public class ArtistProfilePage : BasePage
    {
        private static readonly By FollowButton = By.CssSelector("button.follow");
        private static readonly By UnfollowButton = By.CssSelector("button.unfollow");

        public ArtistProfilePage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public ArtistProfilePage Open(Guid artistId)
        {
            GoTo($"/Artists/Details/{artistId}");
            Driver.WaitForVisible(By.CssSelector("h1.display-2"));
            return this;
        }

        public string FullName => Heading("h1.display-2");

        // the numbers under the name: "2 Artworks", "0 Events", "1 Followers"
        public int ArtworksCount => Counter("Artworks");

        public int FollowersCount => Counter("Followers");

        public bool ShowsFollowButton => Driver.IsVisible(FollowButton);

        public bool ShowsUnfollowButton => Driver.IsVisible(UnfollowButton);

        public bool ShowsEditButtons => Driver.IsVisible(By.XPath("//button[normalize-space()='Edit profile']"));

        public void Follow()
        {
            Driver.WaitAndClick(FollowButton);
            Driver.WaitForVisible(UnfollowButton);
        }

        public void Unfollow()
        {
            Driver.WaitAndClick(UnfollowButton);
            Driver.WaitForVisible(FollowButton);
        }

        public void ClickEditProfile()
        {
            Driver.WaitAndClick(By.XPath("//button[normalize-space()='Edit profile']"));
            Driver.WaitForUrlContaining("/Artists/Edit/");
        }

        public void ClickDeleteProfile()
        {
            Driver.WaitAndClick(By.XPath("//button[normalize-space()='Delete profile']"));
            Driver.WaitForUrlContaining("/Artists/Delete/");
        }

        private int Counter(string label) =>
            int.Parse(Driver.WaitForVisible(By.XPath(
                $"//span[span[contains(@class,'fs-4')] and contains(normalize-space(.),'{label}')]/span")).Text.Trim());
    }

    // /Users/Edit/{id} and /Artists/Edit/{id}
    public class EditProfilePage : BasePage
    {
        private static readonly By Name = By.Id("Name");
        private static readonly By Surname = By.Id("Surname");
        private static readonly By Biography = By.Id("Biography");
        private static readonly By Submit = By.CssSelector("form input[type='submit'][value='Save changes']");

        public EditProfilePage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public EditProfilePage Change(string name, string surname, string biography = null)
        {
            Driver.Type(Name, name);
            Driver.Type(Surname, surname);
            if (biography != null) Driver.Type(Biography, biography);
            return this;
        }

        public void Save()
        {
            Driver.WaitAndClick(Submit);
            Driver.Wait().Until(d => d.Url.Contains("/Users/Details/") || d.Url.Contains("/Artists/Details/"));
        }

        public void ClickChangePassword()
        {
            Driver.WaitAndClick(By.XPath("//a[normalize-space()='Change password']"));
            Driver.WaitForUrlContaining("/Manage/ChangePassword");
        }
    }

    // /Manage/ChangePassword
    public class ChangePasswordPage : BasePage
    {
        private static readonly By OldPassword = By.Id("OldPassword");
        private static readonly By NewPassword = By.Id("NewPassword");
        private static readonly By ConfirmPassword = By.Id("ConfirmPassword");
        private static readonly By Submit = By.CssSelector("form input[type='submit'][value='Change password']");
        private static readonly By Summary = By.CssSelector("[data-valmsg-summary='true'], .validation-summary-errors");

        public ChangePasswordPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public void Fill(string currentPassword, string newPassword, string confirmPassword = null)
        {
            Driver.Type(OldPassword, currentPassword);
            Driver.Type(NewPassword, newPassword);
            Driver.Type(ConfirmPassword, confirmPassword ?? newPassword);
            Driver.WaitAndClick(Submit);
        }

        // the validation summary once it shows a message
        public string Errors => Driver.Wait().Until(d => d.FindElements(Summary)
            .Select(e => e.Text)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)));
    }
}
