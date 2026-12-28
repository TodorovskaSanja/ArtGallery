using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;

namespace ArtGallery.UITests.Infrastructure
{
    // ARTGALLERY_UI_BROWSER - chrome (default)/edge/firefox
    // ARTGALLERY_UI_HEADLESS -  runs without a window (headless)
    public static class Browser
    {
        public static IWebDriver Create()
        {
            var browser = (Environment.GetEnvironmentVariable("ARTGALLERY_UI_BROWSER") ?? "chrome").ToLowerInvariant();
            var headless = !string.Equals(Environment.GetEnvironmentVariable("ARTGALLERY_UI_HEADLESS"), "true", StringComparison.OrdinalIgnoreCase);

            IWebDriver driver = browser switch
            {
                "edge" => new EdgeDriver(Configure(new EdgeOptions(), headless)),
                "firefox" => new FirefoxDriver(ConfigureFirefox(new FirefoxOptions(), headless)),
                _ => new ChromeDriver(Configure(new ChromeOptions(), headless))
            };

            driver.Manage().Window.Size = new System.Drawing.Size(1400, 1000);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
            return driver;
        }

        private static T Configure<T>(T options, bool headless) where T : ChromiumOptions
        {
            if (headless) options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1400,1000");
            options.AddArgument("--disable-search-engine-choice-screen");
            options.AddArgument("--lang=en-US");
            return options;
        }

        private static FirefoxOptions ConfigureFirefox(FirefoxOptions options, bool headless)
        {
            if (headless) options.AddArgument("-headless");
            return options;
        }
    }
}
