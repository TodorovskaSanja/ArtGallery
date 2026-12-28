namespace ArtGallery.UITests.Pages
{
    public abstract class BasePage
    {
        protected BasePage(IWebDriver driver, string baseUrl)
        {
            Driver = driver;
            BaseUrl = baseUrl;
        }

        protected IWebDriver Driver { get; }

        protected string BaseUrl { get; }

        public NavBar NavBar => new(Driver);

        public string Title => Driver.Title;

        public string Heading(string css = "h1, h2") => Driver.WaitForVisible(By.CssSelector(css)).Text.Trim();

        public bool PageContains(string text) => Driver.PageSource.Contains(text, StringComparison.Ordinal);

        protected void GoTo(string path) => Driver.Navigate().GoToUrl(BaseUrl + path);
    }

    public class NavBar
    {
        private static readonly By LoginLink = By.Id("loginLink");
        private static readonly By RegisterLink = By.Id("registerLink");
        private static readonly By LogoutLink = By.XPath("//nav//a[normalize-space()='Log out']");
        private static readonly By CartLink = By.CssSelector("nav a[href^='/Users/Cart/']");
        private static readonly By FavoritesLink = By.CssSelector("nav a[href^='/Users/Favorites/']");
        private static readonly By TicketsLink = By.CssSelector("nav a[href^='/Tickets/Index/']");
        private static readonly By ProfileLink = By.CssSelector("nav a[title='Manage']");

        private readonly IWebDriver _driver;

        public NavBar(IWebDriver driver)
        {
            _driver = driver;
        }

        public bool IsLoggedIn => _driver.IsPresent(LogoutLink);

        public bool ShowsLoginLink => _driver.IsVisible(LoginLink);

        public bool ShowsUserIcons => _driver.IsPresent(CartLink) && _driver.IsPresent(FavoritesLink) && _driver.IsPresent(TicketsLink);

        public void ClickMenu(string text) => _driver.WaitAndClick(By.XPath($"//nav//a[normalize-space()='{text}']"));

        public void ClickLogIn() => _driver.WaitAndClick(LoginLink);

        public void ClickLogOut() => _driver.WaitAndClick(LogoutLink);

        public void OpenCart() => _driver.WaitAndClick(CartLink);

        public void OpenFavorites()
        {
            _driver.WaitAndClick(FavoritesLink);
            _driver.WaitForUrlContaining("/Users/Favorites/");
        }

        public void OpenTickets()
        {
            _driver.WaitAndClick(TicketsLink);
            _driver.WaitForUrlContaining("/Tickets/Index/");
        }

        // the person icon
        public void OpenProfile()
        {
            _driver.WaitAndClick(ProfileLink);
            _driver.Wait().Until(d => d.Url.Contains("/Users/Details/") || d.Url.Contains("/Artists/Details/"));
        }

        public void Register(bool asArtist)
        {
            _driver.WaitAndClick(RegisterLink);
            var dialog = new BootboxDialog(_driver);
            dialog.ChooseRadio(asArtist ? "2" : "1");
            dialog.Confirm();
        }
    }

    // register type, approve/reject event, or sell artwork modal
    public class BootboxDialog
    {
        private static readonly By Dialog = By.CssSelector(".bootbox.modal.show");
        private static readonly By ConfirmButton = By.CssSelector(".bootbox.modal.show .bootbox-accept");
        private static readonly By CancelButton = By.CssSelector(".bootbox.modal.show .bootbox-cancel");
        private static readonly By TextInput = By.CssSelector(".bootbox.modal.show .bootbox-input");

        private readonly IWebDriver _driver;

        public BootboxDialog(IWebDriver driver)
        {
            _driver = driver;
            _driver.WaitForVisible(Dialog);
        }

        public string Title => _driver.FindElement(By.CssSelector(".bootbox.modal.show .modal-title")).Text;

        public void ChooseRadio(string value) =>
            _driver.WaitAndClick(By.XPath($"//div[contains(@class,'bootbox')]//input[@type='radio' and @value='{value}']/ancestor::label[1]"));

        public void TypeText(string text) => _driver.Type(TextInput, text);

        public void Confirm()
        {
            _driver.WaitAndClick(ConfirmButton);
            _driver.Wait().Until(d => !d.IsVisible(Dialog));
        }

        public void Cancel()
        {
            _driver.WaitAndClick(CancelButton);
            _driver.Wait().Until(d => !d.IsVisible(Dialog));
        }
    }

    // the "Deleting is permanent" pages: /Tickets, /Artworks, /Events, /Users and /Artists Delete
    public class DeleteConfirmationPage : BasePage
    {
        private static readonly By DeleteButton = By.CssSelector("form input[type='submit'].btn-danger");

        public DeleteConfirmationPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public string PageHeading => Heading("h2.display-4");

        public void Confirm() => Driver.WaitAndClick(DeleteButton);
    }
}
