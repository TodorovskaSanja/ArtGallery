namespace ArtGallery.UITests.Infrastructure
{
    // explicit waits: the page is checked repeatedly until the condition is true (max 10s)
    public static class WaitExtensions
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

        public static WebDriverWait Wait(this IWebDriver driver, TimeSpan? timeout = null)
        {
            var wait = new WebDriverWait(driver, timeout ?? DefaultTimeout);
            wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
            return wait;
        }

        public static IWebElement WaitForVisible(this IWebDriver driver, By by) =>
            driver.Wait().Until(d =>
            {
                var element = d.FindElement(by);
                return element.Displayed ? element : null;
            });

        public static void WaitAndClick(this IWebDriver driver, By by) =>
            driver.Wait().Until(d =>
            {
                var element = d.FindElement(by);
                if (!element.Displayed || !element.Enabled) return false;
                try
                {
                    element.Click();
                    return true;
                }
                catch (ElementClickInterceptedException)
                {
                    return false;   // for example a dialog is still fading in
                }
            });

        public static void WaitForUrlContaining(this IWebDriver driver, string part) =>
            driver.Wait().Until(d => d.Url.Contains(part, StringComparison.OrdinalIgnoreCase));

        public static bool IsPresent(this IWebDriver driver, By by) => driver.FindElements(by).Count > 0;

        public static bool IsVisible(this IWebDriver driver, By by) => driver.FindElements(by).Any(e => e.Displayed);

        public static IAlert WaitForAlert(this IWebDriver driver) =>
            driver.Wait().Until(d =>
            {
                try { return d.SwitchTo().Alert(); }
                catch (NoAlertPresentException) { return null; }
            });

        // clears a field and types a value
        public static void Type(this IWebDriver driver, By by, string text)
        {
            var element = driver.WaitForVisible(by);
            element.Clear();
            element.SendKeys(text);
        }
    }
}
