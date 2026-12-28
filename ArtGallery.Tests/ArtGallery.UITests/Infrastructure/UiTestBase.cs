using System.Reflection;
using Xunit.Abstractions;

namespace ArtGallery.UITests.Infrastructure
{
    // base class for the browser tests
    public abstract class UiTestBase : IDisposable
    {
        protected UiTestBase(UiTestApp app, ITestOutputHelper output)
        {
            App = app;
            Output = output;
            Driver = Browser.Create();
        }

        protected UiTestApp App { get; }

        protected ITestOutputHelper Output { get; }

        protected IWebDriver Driver { get; }

        protected ApiSeeder Api => App.Api;

        protected T Page<T>() where T : BasePage => (T)Activator.CreateInstance(typeof(T), Driver, App.BaseUrl);

        protected void LogInAs(string email, string password)
        {
            Page<LoginPage>().Open().LogIn(email, password);
            Driver.Wait().Until(d => new NavBar(d).IsLoggedIn);
        }

        protected void LogInAs(TestAccount account) => LogInAs(account.Email, account.Password);

        protected void LogInAsAdmin() => LogInAs(App.AdminEmail, App.AdminPassword);

        public void Dispose()
        {
            try
            {
                SaveScreenshot();
            }
            catch (Exception ex)
            {
                Output.WriteLine($"Could not save a screenshot: {ex.Message}");
            }
            finally
            {
                Driver.Quit();
                Driver.Dispose();
            }
            GC.SuppressFinalize(this);
        }

        private void SaveScreenshot()
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "screenshots");
            Directory.CreateDirectory(directory);

            var file = Path.Combine(directory, $"{CurrentTestName()}.png");
            ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(file);
            Output.WriteLine($"Screenshot: {file}");
        }

        private string CurrentTestName()
        {
            var field = Output.GetType().GetField("test", BindingFlags.Instance | BindingFlags.NonPublic);
            var name = (field?.GetValue(Output) as ITest)?.DisplayName ?? $"{GetType().Name}.{DateTime.Now:HHmmssfff}";
            name = name.Replace("ArtGallery.UITests.Tests.", "");
            return string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        }
    }
}
