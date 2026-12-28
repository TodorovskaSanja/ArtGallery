namespace ArtGallery.IntegrationTests.Api
{
    //registration, login and tokens
    [Collection(IntegrationTestCollection.Name)]
    public class AuthApiTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public AuthApiTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Register_User_Returns201WithToken_AndCreatesTheProfile()
        {
            var email = ApiHelpers.UniqueEmail("user");
            var client = _factory.CreateApiClient();

            var response = await client.PostJsonAsync("/api/auth/register", new RegisterDto
            {
                Email = email,
                Password = ApiHelpers.DefaultPassword,
                AccountType = Role.User,
                Name = "Ana",
                Surname = "Petrova"
            });

            await response.AssertStatusAsync(HttpStatusCode.Created);
            var auth = await response.ReadJsonAsync<AuthResponseDto>();
            Assert.False(string.IsNullOrWhiteSpace(auth.Token));
            Assert.Equal(new[] { "User" }, auth.Roles);
            Assert.NotNull(auth.ProfileId);

            var profile = _factory.InDb(db => db.GalleryUsers.AsNoTracking().SingleOrDefault(u => u.Email == email));
            Assert.NotNull(profile);
            Assert.Equal(auth.ProfileId, profile.Id);
            Assert.Equal(Constants.ProfilePicture, profile.ImageURL);
        }

        [Fact]
        public async Task Register_Artist_CreatesAnArtistProfile()
        {
            var artist = await _factory.RegisterArtistAsync("Marko", "Kostov");

            var profile = _factory.InDb(db => db.Artists.AsNoTracking().SingleOrDefault(a => a.Email == artist.Email));
            Assert.NotNull(profile);
            Assert.Equal(artist.ProfileId, profile.Id);
            Assert.Equal(0, profile.NumFollowers);
        }

        [Fact]
        public async Task Register_WithAnEmailThatExists_Returns409()
        {
            var existing = await _factory.RegisterUserAsync();

            var response = await _factory.CreateApiClient().PostJsonAsync("/api/auth/register", new RegisterDto
            {
                Email = existing.Email,
                Password = ApiHelpers.DefaultPassword,
                AccountType = Role.User,
                Name = "Someone",
                Surname = "Else"
            });

            await response.AssertStatusAsync(HttpStatusCode.Conflict);
        }

        [Theory]
        [InlineData("abcdef")]     // no digit, uppercase or symbol
        [InlineData("Abc123")]     // no symbol
        [InlineData("ABC12!")]     // no lowercase
        public async Task Register_WithAWeakPassword_Returns400ProblemDetails(string password)
        {
            var response = await _factory.CreateApiClient().PostJsonAsync("/api/auth/register", new RegisterDto
            {
                Email = ApiHelpers.UniqueEmail("weak"),
                Password = password,
                AccountType = Role.User,
                Name = "Weak",
                Surname = "Password"
            });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task Register_AsAdmin_IsNotAllowed()
        {
            var response = await _factory.CreateApiClient().PostJsonAsync("/api/auth/register", new RegisterDto
            {
                Email = ApiHelpers.UniqueEmail("sneaky"),
                Password = ApiHelpers.DefaultPassword,
                AccountType = Role.Admin,
                Name = "Sneaky",
                Surname = "Admin"
            });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Login_ReturnsAToken_ThatIdentifiesTheCaller()
        {
            var registered = await _factory.RegisterArtistAsync();

            var loggedIn = await _factory.LoginAsync(registered.Email, registered.Password);
            var response = await loggedIn.Client.GetAsync("/api/auth/me");

            await response.AssertStatusAsync(HttpStatusCode.OK);
            var me = await response.ReadJsonAsync<CurrentUserDto>();
            Assert.Equal(registered.Email, me.Email);
            Assert.Equal(new[] { "Artist" }, me.Roles);
            Assert.Equal("Artist", me.ProfileType);
            Assert.Equal(registered.ProfileId, me.ProfileId);
        }

        [Fact]
        public async Task Login_WithAWrongPassword_Returns401()
        {
            var registered = await _factory.RegisterUserAsync();

            var response = await _factory.CreateApiClient().PostJsonAsync("/api/auth/login",
                new LoginDto { Email = registered.Email, Password = "Wrong123!" });

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Login_WithAnUnknownEmail_Returns401()
        {
            var response = await _factory.CreateApiClient().PostJsonAsync("/api/auth/login",
                new LoginDto { Email = ApiHelpers.UniqueEmail("nobody"), Password = ApiHelpers.DefaultPassword });

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task SeededAdmin_CanLogIn()
        {
            var admin = await _factory.LoginAdminAsync();

            var me = await (await admin.Client.GetAsync("/api/auth/me")).ReadJsonAsync<CurrentUserDto>();

            Assert.Equal(ArtGalleryWebFactory.AdminEmail, me.Email);
            Assert.Contains("Admin", me.Roles);
            Assert.Null(me.ProfileId);
        }

        [Fact]
        public async Task Me_WithoutAToken_Returns401()
        {
            var response = await _factory.CreateApiClient().GetAsync("/api/auth/me");

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Me_WithAnInvalidToken_Returns401()
        {
            var client = _factory.CreateApiClient().WithToken("this.is.not-a-valid-token");

            var response = await client.GetAsync("/api/auth/me");

            await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
        }
    }
}
