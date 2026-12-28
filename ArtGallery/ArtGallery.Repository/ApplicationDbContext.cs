using ArtGallery.Domain.Models;
using ArtGallery.Domain.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Repository
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // IdentityDbContext already exposes "Users" for the login accounts (AspNetUsers),
        // so the gallery profiles are exposed as GalleryUsers and stored in the "Users" table.
        public virtual DbSet<User> GalleryUsers { get; set; }
        public virtual DbSet<Artist> Artists { get; set; }
        public virtual DbSet<Artwork> Artworks { get; set; }
        public virtual DbSet<Event> Events { get; set; }
        public virtual DbSet<Ticket> Tickets { get; set; }
        public virtual DbSet<Order> Orders { get; set; }
        public virtual DbSet<OrderArtwork> OrderArtworks { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<User>().ToTable("Users");

            // Enums are stored as text ("ForSale", "Rejected", ...) so the tables stay readable.
            builder.Entity<Artwork>().Property(a => a.Category).HasConversion<string>().HasMaxLength(32);
            builder.Entity<Artwork>().Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
            builder.Entity<Event>().Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            builder.Entity<Order>().Property(o => o.ShippingMethod).HasConversion<string>().HasMaxLength(32);

            // USER - ARTWORK (three separate many-to-many relationships)
            builder.Entity<User>()
                .HasMany(u => u.Cart)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserCart",
                    r => r.HasOne<Artwork>().WithMany().HasForeignKey("ArtworkId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<User>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade));

            builder.Entity<User>()
                .HasMany(u => u.FavoriteArtworks)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserFavoriteArtworks",
                    r => r.HasOne<Artwork>().WithMany().HasForeignKey("ArtworkId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<User>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade));

            builder.Entity<User>()
                .HasMany(u => u.PurchasedArtworks)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserPurchasedArtworks",
                    r => r.HasOne<Artwork>().WithMany().HasForeignKey("ArtworkId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<User>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade));

            // USER - ARTIST
            builder.Entity<User>()
                .HasMany(u => u.FollowedArtists)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserFollowedArtists",
                    r => r.HasOne<Artist>().WithMany().HasForeignKey("ArtistId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<User>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade));

            // ARTIST - ARTWORK
            builder.Entity<Artwork>()
                .HasOne(a => a.Artist)
                .WithMany(ar => ar.Artworks)
                .HasForeignKey(a => a.ArtistId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // ARTIST - EVENT
            builder.Entity<Event>()
                .HasOne(e => e.Artist)
                .WithMany(a => a.Events)
                .HasForeignKey(e => e.ArtistId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // USER - ORDER
            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // ORDER - ARTWORK (many-to-many)
            builder.Entity<Order>()
                .HasMany(o => o.Artworks)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "OrderPurchasedArtworks",
                    r => r.HasOne<Artwork>().WithMany().HasForeignKey("ArtworkId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne<Order>().WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade));

            // ORDER - ORDER ARTWORK (snapshot rows)
            builder.Entity<OrderArtwork>()
                .HasOne(oa => oa.Order)
                .WithMany(o => o.OrderArtworks)
                .HasForeignKey(oa => oa.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // USER - TICKET
            builder.Entity<Ticket>()
                .HasOne(t => t.User)
                .WithMany(u => u.Tickets)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // EVENT - TICKET (deleting an event deletes its tickets)
            builder.Entity<Ticket>()
                .HasOne(t => t.Event)
                .WithMany()
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
