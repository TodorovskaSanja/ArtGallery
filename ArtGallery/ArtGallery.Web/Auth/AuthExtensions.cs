using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.Web.Auth
{
    public static class AuthExtensions
    {
        // Adds JWT bearer authentication for the API, next to the Identity cookie used by the website.
        public static IServiceCollection AddApiJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection(JwtSettings.SectionName);
            var settings = section.Get<JwtSettings>()
                ?? throw new InvalidOperationException("The 'Jwt' section is missing from appsettings.json.");

            if (string.IsNullOrWhiteSpace(settings.Key) || Encoding.UTF8.GetByteCount(settings.Key) < 32)
            {
                throw new InvalidOperationException("Jwt:Key must be at least 32 characters long.");
            }

            services.Configure<JwtSettings>(section);
            services.AddScoped<ITokenService, JwtTokenService>();

            services.AddAuthentication()
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    // Keep claim types exactly as they are written in the token.
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = settings.Issuer,
                        ValidateAudience = true,
                        ValidAudience = settings.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromMinutes(1),
                        NameClaimType = ClaimTypes.Name,
                        RoleClaimType = ClaimTypes.Role
                    };
                });

            return services;
        }

        // Makes every /api request use only the bearer token (never the website's login cookie),
        // also on endpoints that allow anonymous access, so the API sees the caller's roles there too.
        // Call after UseAuthentication and before UseAuthorization.
        public static IApplicationBuilder UseApiBearerAuthentication(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    var header = context.Request.Headers.Authorization.ToString();
                    var principal = new ClaimsPrincipal(new ClaimsIdentity());

                    if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        var result = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
                        if (result.Succeeded && result.Principal != null)
                        {
                            principal = result.Principal;
                        }
                    }

                    context.User = principal;
                }

                await next();
            });
        }
    }
}
