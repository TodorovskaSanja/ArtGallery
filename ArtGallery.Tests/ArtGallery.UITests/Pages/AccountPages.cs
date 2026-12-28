namespace ArtGallery.UITests.Pages
{
    // /Account/Login
    public class LoginPage : BasePage
    {
        private static readonly By Email = By.Id("Email");
        private static readonly By Password = By.Id("Password");
        private static readonly By Submit = By.CssSelector("#loginForm input[type='submit']");
        private static readonly By Summary = By.CssSelector("#loginForm .validation-summary-errors");

        public LoginPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public LoginPage Open()
        {
            GoTo("/Account/Login");
            Driver.WaitForVisible(Email);
            return this;
        }

        public void LogIn(string email, string password)
        {
            Driver.Type(Email, email);
            Driver.Type(Password, password);
            Driver.WaitAndClick(Submit);
        }

        public string ErrorSummary => Driver.WaitForVisible(Summary).Text;

        public string FieldError(string field) =>
            Driver.WaitForVisible(By.CssSelector($"span[data-valmsg-for='{field}']")).Text;
    }

    // /Account/Register?id=1|2 (email and password)
    public class RegisterPage : BasePage
    {
        private static readonly By Email = By.Id("Email");
        private static readonly By Password = By.Id("Password");
        private static readonly By ConfirmPassword = By.Id("ConfirmPassword");
        private static readonly By Submit = By.CssSelector("input[type='submit'][value='Continue']");
        private static readonly By Summary = By.CssSelector("[data-valmsg-summary='true'], .validation-summary-errors");

        public RegisterPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public RegisterPage Open(bool asArtist)
        {
            GoTo($"/Account/Register?id={(asArtist ? 2 : 1)}");
            Driver.WaitForVisible(Email);
            return this;
        }

        public void Fill(string email, string password, string confirmPassword = null)
        {
            Driver.Type(Email, email);
            Driver.Type(Password, password);
            Driver.Type(ConfirmPassword, confirmPassword ?? password);
            Driver.WaitAndClick(Submit);
        }

        // the validation summary once it shows a message
        public string Errors => Driver.Wait().Until(d => d.FindElements(Summary)
            .Select(e => e.Text)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)));
    }

    // /Users/Create or /Artists/Create (creating the profile)
    public class CreateProfilePage : BasePage
    {
        private static readonly By Name = By.Id("Name");
        private static readonly By Surname = By.Id("Surname");
        private static readonly By Biography = By.Id("Biography");
        private static readonly By Submit = By.CssSelector("input[type='submit'][value='Create account']");

        public CreateProfilePage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public void Fill(string name, string surname, string biography = null)
        {
            Driver.Type(Name, name);
            Driver.Type(Surname, surname);
            if (biography != null) Driver.Type(Biography, biography);
            Driver.WaitAndClick(Submit);
        }
    }
}
