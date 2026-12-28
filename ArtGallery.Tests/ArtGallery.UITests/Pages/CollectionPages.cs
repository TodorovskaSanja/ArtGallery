namespace ArtGallery.UITests.Pages
{
    // /Users/Favorites/{userId}
    public class FavoritesPage : BasePage
    {
        public FavoritesPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public FavoritesPage Open(Guid userId)
        {
            GoTo($"/Users/Favorites/{userId}");
            Driver.WaitForVisible(By.XPath("//h2[normalize-space()='My favorites']"));
            return this;
        }

        public bool Contains(string artworkName) =>
            Driver.IsVisible(By.XPath($"//div[contains(@class,'card')]//h3[@title='{artworkName}']"));

        public bool ShowsEmptyMessage => Driver.IsVisible(By.XPath("//h3[contains(.,'Your favorites list is empty')]"));

        // clicks the red heart on the artwork's card
        public void Remove(Guid artworkId)
        {
            var heart = By.CssSelector($"img.unfavorite[art-id='{artworkId}']");
            Driver.WaitAndClick(heart);
            Driver.Wait().Until(d => !d.IsPresent(heart));
        }
    }

    // /Orders/Index/{userId}
    public class OrdersPage : BasePage
    {
        public OrdersPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public OrdersPage Open(Guid userId)
        {
            GoTo($"/Orders/Index/{userId}");
            Driver.WaitForVisible(By.XPath("//h2[normalize-space()='Orders']"));
            return this;
        }

        // the link in the order's first cell
        private static By OrderLink(Guid orderId) => By.CssSelector($"td > a[href='/Orders/Details/{orderId}']");

        public bool Contains(Guid orderId) => Driver.IsVisible(OrderLink(orderId));

        public bool ShowsEmptyMessage => Driver.IsVisible(By.XPath("//h3[contains(.,'You have no orders yet')]"));

        // the last column of the order's row
        public string TotalOf(Guid orderId) =>
            Driver.FindElement(By.XPath($"//a[@href='/Orders/Details/{orderId}']/ancestor::tr[1]/td[last()]")).Text.Trim();

        public void OpenOrder(Guid orderId)
        {
            Driver.WaitAndClick(OrderLink(orderId));
            Driver.WaitForUrlContaining($"/Orders/Details/{orderId}");
        }
    }

    // /Tickets/Index/{userId}
    public class TicketsPage : BasePage
    {
        public TicketsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public TicketsPage Open(Guid userId)
        {
            GoTo($"/Tickets/Index/{userId}");
            Driver.WaitForVisible(By.XPath("//h2[normalize-space()='Tickets']"));
            return this;
        }

        private static By Card(string eventName) =>
            By.XPath($"//div[contains(@class,'ticket-card')][h3[normalize-space()='{eventName}']]");

        public bool Contains(string eventName) => Driver.IsVisible(Card(eventName));

        public bool ShowsEmptyMessage => Driver.IsVisible(By.XPath("//h3[contains(.,'You have no purchased tickets')]"));

        public string PriceOf(string eventName) =>
            Driver.FindElement(Card(eventName)).FindElement(By.XPath(".//h5[starts-with(normalize-space(),'Price')]")).Text.Trim();

        public void OpenTicket(string eventName)
        {
            Driver.WaitAndClick(Card(eventName));
            Driver.WaitForUrlContaining("/Tickets/Details/");
        }
    }

    // /Tickets/Details/{id}
    public class TicketDetailsPage : BasePage
    {
        public TicketDetailsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public TicketDetailsPage Open(Guid ticketId)
        {
            GoTo($"/Tickets/Details/{ticketId}");
            Driver.WaitForVisible(By.XPath("//h2[normalize-space()='Ticket info']"));
            return this;
        }

        public string EventName => Heading("h2.display-6");

        public string NumberOfTickets =>
            Driver.FindElement(By.XPath("//img[contains(@src,'people.png')]/following-sibling::span[1]")).Text.Trim();

        public string PriceText =>
            Driver.FindElement(By.XPath("//h5[starts-with(normalize-space(),'Price')]")).Text.Trim();

        private static readonly By CancelButton = By.Id("btn-cancel-ticket");

        public bool ShowsCancelButton => Driver.IsVisible(CancelButton);

        public void ClickCancel()
        {
            Driver.WaitAndClick(CancelButton);
            Driver.WaitForUrlContaining("/Tickets/Delete/");
        }
    }
}
