namespace ArtGallery.UITests.Pages
{
    // /Events/Details/{id}
    public class EventDetailsPage : BasePage
    {
        private static readonly By ApproveButton = By.Id("btn-approve");
        private static readonly By DenyButton = By.Id("btn-deny");
        private static readonly By BuyTicketsButton = By.XPath("//button[normalize-space()='Buy tickets']");

        public EventDetailsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public EventDetailsPage Open(Guid id)
        {
            GoTo($"/Events/Details/{id}");
            Driver.WaitForVisible(By.CssSelector("h2.display-2"));
            return this;
        }

        public string Name => Heading("h2.display-2");

        public bool ShowsApproveAndDeny => Driver.IsVisible(ApproveButton) && Driver.IsVisible(DenyButton);

        public bool ShowsButton(string text) => Driver.IsVisible(By.XPath($"//button[normalize-space()='{text}']"));

        public bool IsWaitingForApproval => PageContains("Waiting for approval");

        public void Approve()
        {
            Driver.WaitAndClick(ApproveButton);
            new BootboxDialog(Driver).Confirm();
            Driver.Wait().Until(d => !d.IsPresent(ApproveButton));
        }

        public void Deny(string comment)
        {
            Driver.WaitAndClick(DenyButton);
            var dialog = new BootboxDialog(Driver);
            dialog.TypeText(comment);
            dialog.Confirm();
            Driver.Wait().Until(d => !d.IsPresent(DenyButton));
        }

        public void ClickBuyTickets()
        {
            Driver.WaitAndClick(BuyTicketsButton);
            Driver.WaitForUrlContaining("/Tickets/Create/");
        }

        public void ClickEdit()
        {
            Driver.WaitAndClick(By.XPath("//a[normalize-space()='Edit details']"));
            Driver.WaitForUrlContaining("/Events/Edit/");
        }

        public bool ShowsRemoveButton => Driver.IsVisible(By.XPath("//a[normalize-space()='Remove this event']"));

        public void ClickRemove()
        {
            Driver.WaitAndClick(By.XPath("//a[normalize-space()='Remove this event']"));
            Driver.WaitForUrlContaining("/Events/Delete/");
        }
    }

    // /Tickets/Create/{eventId}
    public class BuyTicketsPage : BasePage
    {
        private static readonly By NumTickets = By.Id("num-tickets");
        private static readonly By Price = By.Id("price");
        private static readonly By ProceedToPayment = By.Id("btn-payment");
        private static readonly By CardName = By.Id("model-card-name");
        private static readonly By CardNumber = By.Id("model-card-number");
        private static readonly By CardDate = By.Id("model-card-date");
        private static readonly By CardCvv = By.Id("model-card-cvv");
        private static readonly By ConfirmPurchase = By.Id("btn-placeholder");

        public BuyTicketsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public string PriceText => Driver.WaitForVisible(Price).Text.Trim();

        public BuyTicketsPage SetNumberOfTickets(int count)
        {
            var input = Driver.WaitForVisible(NumTickets);
            input.SendKeys(Keys.Control + "a");
            input.SendKeys(count.ToString());
            return this;
        }

        public void PayWithCard(string name = "Test User", string number = "4111 1111 1111 1111", string expiry = "12/29", string cvv = "123")
        {
            Driver.WaitAndClick(ProceedToPayment);
            Driver.Type(CardName, name);
            Driver.Type(CardNumber, number);
            Driver.Type(CardDate, expiry);
            Driver.Type(CardCvv, cvv);
            Driver.WaitAndClick(ConfirmPurchase);
        }
    }

    // /Events/Create and /Events/Edit/{id} (the same form)
    public class EventFormPage : BasePage
    {
        private static readonly By Name = By.Id("Name");
        private static readonly By Description = By.Id("Description");
        private static readonly By StartTime = By.Id("StartTime");
        private static readonly By Duration = By.Name("durationHours");
        private static readonly By Charge = By.Id("entry-charge");
        private static readonly By TicketPriceGroup = By.Id("ticket-price");
        private static readonly By TicketPrice = By.CssSelector("#ticket-price input");
        private static readonly By Submit = By.CssSelector("form input[type='submit']");

        public EventFormPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public EventFormPage OpenCreate()
        {
            GoTo("/Events/Create");
            Driver.WaitForVisible(Name);
            return this;
        }

        public bool TicketPriceFieldVisible => Driver.FindElement(TicketPriceGroup).Displayed;

        public string TicketPriceValue => Driver.FindElement(TicketPrice).GetAttribute("value");

        public EventFormPage TypeTicketPrice(int price)
        {
            Driver.Type(TicketPrice, price.ToString());
            return this;
        }

        public EventFormPage ChooseCharge(bool chargeForEntry)
        {
            new SelectElement(Driver.FindElement(Charge)).SelectByText(chargeForEntry ? "Charge for entry" : "Free entry");
            return this;
        }

        public EventFormPage Fill(string name, string description, DateTime start, int durationHours, int? ticketPrice)
        {
            Driver.Type(Name, name);
            Driver.Type(Description, description);
            SetStartTime(start);
            Driver.Type(Duration, durationHours.ToString());
            ChooseCharge(ticketPrice.HasValue);
            if (ticketPrice.HasValue)
            {
                Driver.WaitForVisible(TicketPriceGroup);
                Driver.Type(TicketPrice, ticketPrice.Value.ToString());
            }
            return this;
        }

        public EventFormPage ChangeName(string name)
        {
            Driver.Type(Name, name);
            return this;
        }

        public EventFormPage ChangeDuration(int hours)
        {
            Driver.Type(Duration, hours.ToString());
            return this;
        }

        public void Save()
        {
            Driver.WaitAndClick(Submit);
            Driver.WaitForUrlContaining("/Events/Details/");
        }

        private void SetStartTime(DateTime start)
        {
            var input = Driver.WaitForVisible(StartTime);
            ((IJavaScriptExecutor)Driver).ExecuteScript(
                "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));",
                input, start.ToString("yyyy-MM-dd'T'HH:mm"));
        }
    }
}
