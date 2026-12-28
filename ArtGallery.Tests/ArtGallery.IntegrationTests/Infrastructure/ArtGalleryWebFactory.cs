using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace ArtGallery.IntegrationTests.Infrastructure
{
    // starts the real ArtGallery web app in memory, connected to its own brand-new SQL Server database

    public class ArtGalleryWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string AdminEmail = "admin@gmail.com";
        public const string AdminPassword = "Password1*";

        public string DatabaseName { get; } = $"ArtGalleryDb_IntegrationTests_{Guid.NewGuid():N}";

        public string ConnectionString { get; }

        public ArtGalleryWebFactory()
        {
            var server = Environment.GetEnvironmentVariable("ARTGALLERY_TEST_SQLSERVER");
            ConnectionString = string.IsNullOrWhiteSpace(server)
                ? $@"Server=(localdb)\MSSQLLocalDB;Database={DatabaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
                : $"Server={server};Database={DatabaseName};MultipleActiveResultSets=true;TrustServerCertificate=True";
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // "Testing" instead of "Development" - appsettings.Development.json is not loaded.
            builder.UseEnvironment("Testing");

            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("SeedAdmin:Email", AdminEmail);
            builder.UseSetting("SeedAdmin:Password", AdminPassword);

            builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(ConnectionString,
                    sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
            });
        }

        // starts the app once before the first test - this creates and migrates the database
        public Task InitializeAsync()
        {
            _ = Server;
            return Task.CompletedTask;
        }

        // deletes the test database after the last test
        async Task IAsyncLifetime.DisposeAsync()
        {
            await using (var context = CreateDbContext())
            {
                await context.Database.EnsureDeletedAsync();
            }

            await base.DisposeAsync();
        }

        public HttpClient CreateApiClient() =>
            CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        public ApplicationDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options);

        // run code against the test database with a fresh DbContext
        public T InDb<T>(Func<ApplicationDbContext, T> action)
        {
            using var context = CreateDbContext();
            return action(context);
        }

        public void InDb(Action<ApplicationDbContext> action)
        {
            using var context = CreateDbContext();
            action(context);
        }

        // run code with the app's own services (repositories, services) in a new DI scope
        public T InScope<T>(Func<IServiceProvider, T> action)
        {
            using var scope = Services.CreateScope();
            return action(scope.ServiceProvider);
        }

        public void InScope(Action<IServiceProvider> action)
        {
            using var scope = Services.CreateScope();
            action(scope.ServiceProvider);
        }
    }

    // each test creates its own data with unique names and emails
    [CollectionDefinition(Name)]
    public class IntegrationTestCollection : ICollectionFixture<ArtGalleryWebFactory>
    {
        public const string Name = "Integration tests";
    }
}
