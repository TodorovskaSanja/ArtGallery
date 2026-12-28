namespace ArtGallery.UITests.Pages
{
    // /Users/Cart/{userId}
    public class CartPage : BasePage
    {
        private static readonly By Total = By.Id("total");
        private static readonly By CheckoutButton = By.XPath("//a[normalize-space()='Checkout']");
        private static readonly By EmptyMessage = By.Id("empty-cart");

        public CartPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public CartPage Open(Guid userId)
        {
            GoTo($"/Users/Cart/{userId}");
            Driver.WaitForVisible(By.XPath("//h2[contains(.,'Shopping cart')]"));
            return this;
        }

        public string TotalText => Driver.WaitForVisible(Total).Text.Trim();

        public bool Contains(string artworkName) => Driver.IsVisible(By.XPath($"//table//h5[normalize-space()='{artworkName}']"));

        public bool ShowsEmptyMessage => Driver.IsVisible(EmptyMessage);

        public void Remove(Guid artworkId)
        {
            var button = By.CssSelector($"button.btn-remove-cart[art-id='{artworkId}']");
            Driver.WaitAndClick(button);
            Driver.Wait().Until(d => !d.IsPresent(button));
        }

        public void ClickCheckout()
        {
            Driver.WaitAndClick(CheckoutButton);
            Driver.WaitForUrlContaining("/Users/Checkout/");
        }
    }

    // /Users/Checkout/{userId}: shipping details, then card details
    public class CheckoutPage : BasePage
    {
        private static readonly By Name = By.Id("model-name");
        private static readonly By Surname = By.Id("model-surname");
        private static readonly By Email = By.Id("model-email");
        private static readonly By Address = By.Id("model-address");
        private static readonly By Phone = By.Id("model-phone-number");
        private static readonly By City = By.Id("model-city");
        private static readonly By PostalCode = By.Id("model-postal-code");
        private static readonly By Country = By.Id("model-country");
        private static readonly By Total = By.Id("total");
        private static readonly By Shipping = By.Id("shipping");
        private static readonly By ProceedToPayment = By.Id("btn-payment");
        private static readonly By PaymentForm = By.Id("payment-form");
        private static readonly By CardName = By.Id("model-card-name");
        private static readonly By CardNumber = By.Id("model-card-number");
        private static readonly By CardDate = By.Id("model-card-date");
        private static readonly By CardCvv = By.Id("model-card-cvv");
        private static readonly By ConfirmPurchase = By.Id("btn-placeholder");

        public CheckoutPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public string PrefilledName => Driver.WaitForVisible(Name).GetDomProperty("value");

        public string PrefilledEmail => Driver.WaitForVisible(Email).GetDomProperty("value");

        public string TotalText => Driver.FindElement(Total).Text.Trim();

        public string ShippingText => Driver.FindElement(Shipping).Text.Trim();

        public bool PaymentFormVisible => Driver.FindElement(PaymentForm).Displayed;

        public CheckoutPage FillShippingDetails(string address, string phone, string city, string postalCode, string country)
        {
            Driver.Type(Address, address);
            Driver.Type(Phone, phone);
            Driver.Type(City, city);
            Driver.Type(PostalCode, postalCode);
            Driver.Type(Country, country);
            return this;
        }

        // Clicks the row of the shipping method (the page's script updates the total)
        public CheckoutPage ChooseShipping(ShippingMethod method)
        {
            var radioId = method switch
            {
                ShippingMethod.Pickup => "shipping-gallery",
                ShippingMethod.StandardDelivery => "shipping-standard",
                _ => "shipping-express"
            };
            Driver.WaitAndClick(By.CssSelector($"label[for='{radioId}']"));
            return this;
        }

        public void ClickProceedToPayment() => Driver.WaitAndClick(ProceedToPayment);

        public CheckoutPage GoToPayment()
        {
            ClickProceedToPayment();
            Driver.WaitForVisible(PaymentForm);
            return this;
        }

        public void PayWithCard(string name = "Test User", string number = "4111 1111 1111 1111", string expiry = "12/29", string cvv = "123")
        {
            Driver.Type(CardName, name);
            Driver.Type(CardNumber, number);
            Driver.Type(CardDate, expiry);
            Driver.Type(CardCvv, cvv);
            Driver.WaitAndClick(ConfirmPurchase);
        }
    }

    // /Orders/Details/{id} - shown after a successful checkout
    public class OrderDetailsPage : BasePage
    {
        public OrderDetailsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl) { }

        public string OrderHeading => Heading("h2.display-3");

        public string TotalText =>
            Driver.FindElement(By.XPath("//td[normalize-space()='Total']/following-sibling::td[1]")).Text.Trim();

        public bool ShowsThankYouMessage => PageContains("Thank you. Your order has been received");

        public bool Contains(string artworkName) => Driver.IsPresent(By.XPath($"//h5[normalize-space()='{artworkName}']"));
    }
}
