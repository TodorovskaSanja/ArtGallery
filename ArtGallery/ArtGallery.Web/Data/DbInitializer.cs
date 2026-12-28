using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Web.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // If migrations have been added (recommended), apply them.
            // Otherwise create the schema straight from the model so the app runs out of the box.
            if (context.Database.GetMigrations().Any())
                await context.Database.MigrateAsync();
            else
                await context.Database.EnsureCreatedAsync();

            foreach (var role in Enum.GetNames<Role>())
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            await SeedAdminAsync(scope.ServiceProvider);
        }

        // Creates an admin account if "SeedAdmin:Email" and "SeedAdmin:Password" are configured
        // (they are in appsettings.Development.json, so there is always an admin to test with).
        private static async Task SeedAdminAsync(IServiceProvider provider)
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var email = configuration["SeedAdmin:Email"];
            var password = configuration["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return;

            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            if (await userManager.FindByEmailAsync(email) != null)
                return;

            var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, nameof(Role.Admin));
        }
    }
}
