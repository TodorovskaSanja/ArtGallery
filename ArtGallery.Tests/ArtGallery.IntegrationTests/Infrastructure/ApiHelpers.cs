using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArtGallery.IntegrationTests.Infrastructure
{
    // JSON settings matching the API - camelCase names and enums as text
    public static class Json
    {
        public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };
    }

    public record TestAccount(string Email, string Password, Guid? ProfileId, string Token, HttpClient Client);

    public static class ApiHelpers
    {
        public const string DefaultPassword = "Password1*";

        public static string UniqueEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@gmail.com";

        public static string UniqueToken() => "T" + Guid.NewGuid().ToString("N")[..12];

        public static Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string url, T body) =>
            client.PostAsJsonAsync(url, body, Json.Options);

        public static Task<HttpResponseMessage> PutJsonAsync<T>(this HttpClient client, string url, T body) =>
            client.PutAsJsonAsync(url, body, Json.Options);

        public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response) =>
            await response.Content.ReadFromJsonAsync<T>(Json.Options);

        public static async Task AssertStatusAsync(this HttpResponseMessage response, HttpStatusCode expected)
        {
            if (response.StatusCode != expected)
            {
                var body = await response.Content.ReadAsStringAsync();
                Assert.Fail($"Expected {(int)expected} {expected} but got {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
            }
        }

        public static HttpClient WithToken(this HttpClient client, string token)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        // accounts

        public static Task<TestAccount> RegisterUserAsync(this ArtGalleryWebFactory factory) =>
            factory.RegisterAsync(Role.User, "Test", "User", biography: null);

        public static Task<TestAccount> RegisterArtistAsync(this ArtGalleryWebFactory factory, string name = "Test", string surname = "Artist") =>
            factory.RegisterAsync(Role.Artist, name, surname, biography: "An artist created by the integration tests.");

        public static async Task<TestAccount> RegisterAsync(this ArtGalleryWebFactory factory, Role accountType, string name, string surname, string biography)
        {
            var email = UniqueEmail(accountType.ToString().ToLowerInvariant());
            var client = factory.CreateApiClient();

            var response = await client.PostJsonAsync("/api/auth/register", new RegisterDto
            {
                Email = email,
                Password = DefaultPassword,
                AccountType = accountType,
                Name = name,
                Surname = surname,
                Biography = biography
            });
            await response.AssertStatusAsync(HttpStatusCode.Created);

            var auth = await response.ReadJsonAsync<AuthResponseDto>();
            return new TestAccount(email, DefaultPassword, auth.ProfileId, auth.Token, client.WithToken(auth.Token));
        }

        public static Task<TestAccount> LoginAdminAsync(this ArtGalleryWebFactory factory) =>
            factory.LoginAsync(ArtGalleryWebFactory.AdminEmail, ArtGalleryWebFactory.AdminPassword);

        public static async Task<TestAccount> LoginAsync(this ArtGalleryWebFactory factory, string email, string password)
        {
            var client = factory.CreateApiClient();
            var response = await client.PostJsonAsync("/api/auth/login", new LoginDto { Email = email, Password = password });
            await response.AssertStatusAsync(HttpStatusCode.OK);

            var auth = await response.ReadJsonAsync<AuthResponseDto>();
            return new TestAccount(email, password, auth.ProfileId, auth.Token, client.WithToken(auth.Token));
        }

        // data created through the API

        public static async Task<ArtworkDto> CreateArtworkAsync(
            this TestAccount artist,
            string name = null,
            ArtworkStatus status = ArtworkStatus.ForSale,
            int price = 100,
            ArtworkCategory category = ArtworkCategory.Painting)
        {
            var response = await artist.Client.PostJsonAsync("/api/artworks", new SaveArtworkDto
            {
                Name = name ?? UniqueToken(),
                Category = category,
                Description = "Created by the integration tests.",
                Year = "2026",
                Status = status,
                Price = price
            });
            await response.AssertStatusAsync(HttpStatusCode.Created);
            return await response.ReadJsonAsync<ArtworkDto>();
        }

        public static async Task<EventDto> CreateEventAsync(this TestAccount artist, int ticketPrice = 15, int durationHours = 2, DateTime? startTime = null)
        {
            var response = await artist.Client.PostJsonAsync("/api/events", new SaveEventDto
            {
                Name = UniqueToken(),
                Description = "Created by the integration tests.",
                StartTime = startTime ?? DateTime.Now.AddDays(7),
                DurationHours = durationHours,
                TicketPrice = ticketPrice
            });
            await response.AssertStatusAsync(HttpStatusCode.Created);
            return await response.ReadJsonAsync<EventDto>();
        }
    }
}
