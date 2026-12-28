namespace ArtGallery.UITests.Pages
{
    // /Artworks
    public class ArtworksPage : BasePage
    {
        private static readonly By SearchBox = By.Id("search-string");
        private static readonly By SearchButton = By.Id("btn-search");

        public ArtworksPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public ArtworksPage Open()
        {
            GoTo("/Artworks");
            Driver.WaitForVisible(SearchBox);
            return this;
        }

        public bool ShowsAddToCollectionButton => Driver.IsVisible(By.XPath("//button[contains(.,'Add to collection')]"));

        public void Search(string text, bool pressEnter = false)
        {
            Driver.Type(SearchBox, text);
            if (pressEnter) Driver.FindElement(SearchBox).SendKeys(Keys.Enter);
            else Driver.WaitAndClick(SearchButton);
            Driver.WaitForUrlContaining("/Artworks/Filter");
        }

        // names of the artwork cards on the page
        public IReadOnlyList<string> CardNames =>
            Driver.FindElements(By.CssSelector(".card h3")).Select(e => e.GetDomAttribute("title")).ToList();
    }

    // /Artworks/Details/{id}
    public class ArtworkDetailsPage : BasePage
    {
        private static readonly By AcquireButton = By.XPath("//button[contains(.,'Acquire this artwork')]");
        private static readonly By RemoveFromCartButton = By.XPath("//button[contains(.,'Remove from cart')]");
        private static readonly By AddToFavoritesButton = By.XPath("//button[contains(.,'Add to favorites')]");
        private static readonly By RemoveFromFavoritesButton = By.XPath("//button[contains(.,'Remove from favorites')]");

        public ArtworkDetailsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public ArtworkDetailsPage Open(Guid id)
        {
            GoTo($"/Artworks/Details/{id}");
            Driver.WaitForVisible(By.CssSelector("h2.display-3"));
            return this;
        }

        public string Name => Heading("h2.display-3");

        public string PriceText => Driver.WaitForVisible(By.CssSelector("h5.mt-3")).Text.Trim();

        public bool CanAcquire => Driver.IsVisible(AcquireButton);

        public bool IsInCart => Driver.IsVisible(RemoveFromCartButton);

        public bool IsFavorite => Driver.IsVisible(RemoveFromFavoritesButton);

        public void Acquire()
        {
            Driver.WaitAndClick(AcquireButton);
            Driver.WaitForVisible(RemoveFromCartButton);
        }

        public void AddToFavorites()
        {
            Driver.WaitAndClick(AddToFavoritesButton);
            Driver.WaitForVisible(RemoveFromFavoritesButton);
        }

        // only shown to the artwork's artist
        public void ClickEdit()
        {
            Driver.WaitAndClick(By.XPath("//a[normalize-space()='Edit details']"));
            Driver.WaitForUrlContaining("/Artworks/Edit/");
        }

        public void ClickRemove()
        {
            Driver.WaitAndClick(By.XPath("//a[normalize-space()='Remove this artwork']"));
            Driver.WaitForUrlContaining("/Artworks/Delete/");
        }

        // "Sell artwork" opens a dialog that asks for the price
        public void Sell(int price)
        {
            Driver.WaitAndClick(By.Id("btn-sell"));
            var dialog = new BootboxDialog(Driver);
            dialog.TypeText(price.ToString());
            dialog.Confirm();
            WaitForPrice($"€{price}");
        }

        public void WaitForPrice(string text) =>
            Driver.Wait().Until(d => d.FindElement(By.CssSelector("h5.mt-3")).Text.Trim() == text);
    }

    // /Artworks/Create
    public class CreateArtworkPage : BasePage
    {
        private static readonly By Name = By.Id("Name");
        private static readonly By Category = By.Id("Category");
        private static readonly By Year = By.Id("Year");
        private static readonly By Description = By.Id("Description");
        private static readonly By Status = By.Id("art-status");
        private static readonly By PriceGroup = By.Id("art-price");
        private static readonly By Price = By.Id("Price");
        private static readonly By Submit = By.CssSelector("input[type='submit'][value='Add artwork']");

        public CreateArtworkPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public CreateArtworkPage Open()
        {
            GoTo("/Artworks/Create");
            Driver.WaitForVisible(Name);
            return this;
        }

        public bool PriceFieldVisible => Driver.FindElement(PriceGroup).Displayed;

        public CreateArtworkPage SelectStatus(ArtworkStatus status)
        {
            new SelectElement(Driver.FindElement(Status)).SelectByValue(status.ToString());
            return this;
        }

        public void Fill(string name, ArtworkCategory category, string year, string description, ArtworkStatus status, int? price = null)
        {
            Driver.Type(Name, name);
            new SelectElement(Driver.FindElement(Category)).SelectByValue(category.ToString());
            Driver.Type(Year, year);
            Driver.Type(Description, description);
            SelectStatus(status);
            if (price.HasValue)
            {
                Driver.WaitForVisible(PriceGroup);
                Driver.Type(Price, price.Value.ToString());
            }
        }

        public void Save() => Driver.WaitAndClick(Submit);
    }

    // /Artworks/Edit/{id}
    public class EditArtworkPage : BasePage
    {
        private static readonly By Name = By.Id("Name");
        private static readonly By Category = By.Id("Category");
        private static readonly By Status = By.Id("art-status");
        private static readonly By PriceGroup = By.Id("art-price");
        private static readonly By Price = By.Id("Price");
        private static readonly By Submit = By.CssSelector("form input[type='submit'][value='Save']");

        public EditArtworkPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public string CurrentName => Driver.WaitForVisible(Name).GetDomProperty("value");

        public EditArtworkPage Change(string name, ArtworkCategory category, ArtworkStatus status, int? price = null)
        {
            Driver.Type(Name, name);
            new SelectElement(Driver.FindElement(Category)).SelectByValue(category.ToString());
            new SelectElement(Driver.FindElement(Status)).SelectByValue(status.ToString());
            if (price.HasValue)
            {
                Driver.WaitForVisible(PriceGroup);
                Driver.Type(Price, price.Value.ToString());
            }
            return this;
        }

        public void Save()
        {
            Driver.WaitAndClick(Submit);
            Driver.WaitForUrlContaining("/Artworks/Details/");
        }
    }

    // /Artworks/Filter: search results with the category and status buttons
    public class ArtworkFilterPage : BasePage
    {
        public ArtworkFilterPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public ArtworkFilterPage Open(string category = "All", string status = "All", string search = "")
        {
            GoTo($"/Artworks/Filter?category={category}&status={status}&searchString={search}");
            Driver.WaitForVisible(By.Id("categoryContainer"));
            return this;
        }

        public void ClickCategory(string label) =>
            Driver.WaitAndClick(By.XPath($"//div[@id='categoryContainer']//label[normalize-space()='{label}']"));

        public void ClickStatus(string label) =>
            Driver.WaitAndClick(By.XPath($"//div[@id='statusContainer']//label[normalize-space()='{label}']"));

        // The "x results" heading
        public int ResultCount =>
            Driver.IsVisible(By.XPath("//h3[normalize-space()='No artworks found']"))
                ? 0
                : int.Parse(Driver.FindElement(By.XPath("//h4[contains(normalize-space(),'results')]")).Text.Trim().Split(' ')[0]);

        public IReadOnlyList<string> CardNames =>
            Driver.FindElements(By.CssSelector(".card h3")).Select(e => e.GetDomAttribute("title")).ToList();
    }
}
