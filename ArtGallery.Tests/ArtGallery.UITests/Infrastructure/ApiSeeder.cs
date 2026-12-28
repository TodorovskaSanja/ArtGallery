using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArtGallery.UITests.Infrastructure
{
    // an account created for a test: its login details and API token
    public record TestAccount(string Email, string Password, Guid ProfileId, string Token, string Name, string Surname);
    
    public sealed class ApiSeeder : IDisposable
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly HttpClient _http;
        private readonly string _adminEmail;
        private readonly string _adminPassword;

        public ApiSeeder(string baseUrl, string adminEmail, string adminPassword)
        {
            _http = new HttpClient { BaseAddress = new Uri(baseUrl + "/") };
            _adminEmail = adminEmail;
            _adminPassword = adminPassword;
        }

        public static string UniqueEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@gmail.com";

        // letters only, so it is also valid where names may only contain letters
        public static string UniqueWord()
        {
            const string letters = "abcdefghijklmnopqrstuvwxyz";
            var random = Random.Shared;
            return "Ui" + new string(Enumerable.Range(0, 10).Select(_ => letters[random.Next(letters.Length)]).ToArray());
        }

        public Task<TestAccount> RegisterUserAsync(string name = "Test", string surname = "User") =>
            RegisterAsync(Role.User, name, surname, null);

        public Task<TestAccount> RegisterArtistAsync(string name = "Test", string surname = "Artist") =>
            RegisterAsync(Role.Artist, name, surname, "An artist created by the UI tests");

        private async Task<TestAccount> RegisterAsync(Role type, string name, string surname, string biography)
        {
            var email = UniqueEmail(type.ToString().ToLowerInvariant());
            var auth = await SendAsync<AuthResponseDto>(HttpMethod.Post, "api/auth/register", null, new RegisterDto
            {
                Email = email,
                Password = UiTestApp.DefaultPassword,
                AccountType = type,
                Name = name,
                Surname = surname,
                Biography = biography
            });
            return new TestAccount(email, UiTestApp.DefaultPassword, auth.ProfileId.Value, auth.Token, name, surname);
        }

        public async Task<string> AdminTokenAsync()
        {
            var auth = await SendAsync<AuthResponseDto>(HttpMethod.Post, "api/auth/login", null,
                new LoginDto { Email = _adminEmail, Password = _adminPassword });
            return auth.Token;
        }

        public Task<ArtworkDto> CreateArtworkAsync(TestAccount artist, string name = null, int price = 100,
            ArtworkStatus status = ArtworkStatus.ForSale, ArtworkCategory category = ArtworkCategory.Painting) =>
            SendAsync<ArtworkDto>(HttpMethod.Post, "api/artworks", artist.Token, new SaveArtworkDto
            {
                Name = name ?? UniqueWord(),
                Category = category,
                Description = "Created by the UI tests.",
                Year = "2026",
                Status = status,
                Price = status == ArtworkStatus.ForSale ? price : 0
            });

        public Task<ArtworkDto> GetArtworkAsync(Guid id) =>
            SendAsync<ArtworkDto>(HttpMethod.Get, $"api/artworks/{id}", null);

        public Task AddToCartAsync(TestAccount user, Guid artworkId) =>
            SendAsync<object>(HttpMethod.Post, $"api/me/cart/{artworkId}", user.Token);

        public Task<EventDto> CreateEventAsync(TestAccount artist, int ticketPrice = 20) =>
            SendAsync<EventDto>(HttpMethod.Post, "api/events", artist.Token, new SaveEventDto
            {
                Name = "Exhibition " + UniqueWord(),
                Description = "Created by the UI tests",
                StartTime = DateTime.Now.AddDays(7).Date.AddHours(18),
                DurationHours = 2,
                TicketPrice = ticketPrice
            });

        public async Task<EventDto> CreateApprovedEventAsync(TestAccount artist, int ticketPrice = 20)
        {
            var ev = await CreateEventAsync(artist, ticketPrice);
            await SendAsync<object>(HttpMethod.Post, $"api/events/{ev.Id}/approve", await AdminTokenAsync());
            return ev;
        }

        public Task<EventDto> GetEventAsync(Guid id, string token) =>
            SendAsync<EventDto>(HttpMethod.Get, $"api/events/{id}", token);

        public async Task RejectEventAsync(Guid eventId, string comment) =>
            await SendAsync<object>(HttpMethod.Post, $"api/events/{eventId}/reject", await AdminTokenAsync(),
                new RejectEventDto { Comment = comment });

        public Task<ArtistDto> GetArtistAsync(Guid id) =>
            SendAsync<ArtistDto>(HttpMethod.Get, $"api/artists/{id}", null);

        public Task AddToFavoritesAsync(TestAccount user, Guid artworkId) =>
            SendAsync<object>(HttpMethod.Post, $"api/me/favorites/{artworkId}", user.Token);

        public Task<TicketDto> BuyTicketsAsync(TestAccount user, Guid eventId, int numTickets = 2) =>
            SendAsync<TicketDto>(HttpMethod.Post, "api/tickets", user.Token,
                new BuyTicketDto { EventId = eventId, NumTickets = numTickets });

        // puts the artwork in the user's cart and checks out
        public async Task<OrderDto> BuyArtworkAsync(TestAccount user, Guid artworkId, ShippingMethod shipping = ShippingMethod.Pickup)
        {
            await AddToCartAsync(user, artworkId);
            return await SendAsync<OrderDto>(HttpMethod.Post, "api/me/checkout", user.Token, new CheckoutDto
            {
                Name = user.Name,
                Surname = user.Surname,
                Email = user.Email,
                PhoneNumber = "070123456",
                Address = "Partizanska 1",
                City = "Skopje",
                Country = "North Macedonia",
                ShippingMethod = shipping
            });
        }

        // the status code of a GET request
        public async Task<HttpStatusCode> StatusOfAsync(string url, string token = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (token != null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(request);
            return response.StatusCode;
        }

        private async Task<T> SendAsync<T>(HttpMethod method, string url, string token, object body = null)
        {
            using var request = new HttpRequestMessage(method, url);
            if (token != null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null)
                request.Content = JsonContent.Create(body, body.GetType(), options: Json);

            using var response = await _http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Seeding failed: {method} {url} returned {(int)response.StatusCode}: {text}");

            return string.IsNullOrEmpty(text) ? default : JsonSerializer.Deserialize<T>(text, Json);
        }

        public void Dispose() => _http.Dispose();
    }
}
