using System.Net;
using System.Net.Sockets;
using ArtGallery.Repository;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace ArtGallery.UITests.Infrastructure
{
    public class UiTestApp : IAsyncLifetime
    {
        public const string DefaultPassword = "Password1*";

        private UiAppFactory _factory;

        public string BaseUrl { get; private set; }

        public string AdminEmail { get; } = Environment.GetEnvironmentVariable("ARTGALLERY_UI_ADMIN_EMAIL") ?? "admin@gmail.com";

        public string AdminPassword { get; } = Environment.GetEnvironmentVariable("ARTGALLERY_UI_ADMIN_PASSWORD") ?? "Password1*";

        // creates test data through the JSON API
        public ApiSeeder Api { get; private set; }

        public Task InitializeAsync()
        {
            var externalUrl = Environment.GetEnvironmentVariable("ARTGALLERY_UI_BASEURL");
            if (!string.IsNullOrWhiteSpace(externalUrl))
            {
                BaseUrl = externalUrl.TrimEnd('/');
            }
            else
            {
                var port = FindFreePort();
                _factory = new UiAppFactory(AdminEmail, AdminPassword);
                _factory.UseKestrel(port);
                _factory.StartServer();
                BaseUrl = $"http://localhost:{port}";
            }

            Api = new ApiSeeder(BaseUrl, AdminEmail, AdminPassword);
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            Api?.Dispose();
            if (_factory != null)
            {
                await _factory.DeleteDatabaseAsync();
                await _factory.DisposeAsync();
            }
        }

        private static int FindFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private sealed class UiAppFactory : WebApplicationFactory<Program>
        {
            private readonly string _adminEmail;
            private readonly string _adminPassword;
            private readonly string _connectionString;

            public UiAppFactory(string adminEmail, string adminPassword)
            {
                _adminEmail = adminEmail;
                _adminPassword = adminPassword;

                var databaseName = $"ArtGalleryDb_UiTests_{Guid.NewGuid():N}";
                var server = Environment.GetEnvironmentVariable("ARTGALLERY_TEST_SQLSERVER");
                _connectionString = string.IsNullOrWhiteSpace(server)
                    ? $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
                    : $"Server={server};Database={databaseName};MultipleActiveResultSets=true;TrustServerCertificate=True";
            }

            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
                builder.UseSetting("SeedAdmin:Email", _adminEmail);
                builder.UseSetting("SeedAdmin:Password", _adminPassword);
                builder.ConfigureLogging(logging => logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Warning));

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(_connectionString,
                        sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
                });
            }

            public async Task DeleteDatabaseAsync()
            {
                var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(_connectionString).Options;
                await using var context = new ApplicationDbContext(options);
                await context.Database.EnsureDeletedAsync();
            }
        }
    }

    // all UI test classes share one running app
    [CollectionDefinition(Name)]
    public class UiTestCollection : ICollectionFixture<UiTestApp>
    {
        public const string Name = "UI tests";
    }
}
