namespace ArtGallery.Web.Auth
{
    // Settings for the API tokens, read from the "Jwt" section of appsettings.json.
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        // Secret used to sign tokens. At least 32 characters; keep it out of source control in production.
        public string Key { get; set; }

        public string Issuer { get; set; }

        public string Audience { get; set; }

        public int ExpiresMinutes { get; set; } = 120;
    }
}
