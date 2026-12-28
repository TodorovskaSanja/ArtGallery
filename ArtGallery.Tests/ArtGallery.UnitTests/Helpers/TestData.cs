using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;

namespace ArtGallery.UnitTests.Helpers
{
    //small builders for domain objects with sensible defaults
    public static class TestData
    {
        public static Artist Artist(string email = "artist@gmail.com", string name = "Jane", string surname = "Doe") => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Surname = surname,
            Email = email,
            Biography = "Painter",
            ImageURL = "/img/jane.png",
            NumFollowers = 0
        };

        public static Artwork Artwork(
            Artist artist = null,
            string name = "Sunset",
            ArtworkCategory category = ArtworkCategory.Painting,
            ArtworkStatus status = ArtworkStatus.ForSale,
            int price = 100)
        {
            var artwork = new Artwork
            {
                Id = Guid.NewGuid(),
                Name = name,
                Category = category,
                Description = "Oil on canvas",
                Year = "2025",
                ImageURL = "/img/art.png",
                Status = status,
                Price = price,
                Artist = artist,
                ArtistId = artist?.Id,
                ArtistName = artist != null ? $"{artist.Name} {artist.Surname}" : null
            };
            artist?.Artworks.Add(artwork);
            return artwork;
        }

        public static Event Event(
            Artist artist = null,
            EventStatus status = EventStatus.Approved,
            DateTime? startTime = null,
            int ticketPrice = 5)
        {
            var start = startTime ?? DateTime.Now.AddDays(7);
            var ev = new Event
            {
                Id = Guid.NewGuid(),
                Name = "Exhibition",
                Description = "New works",
                StartTime = start,
                Duration = TimeSpan.FromHours(2),
                EndTime = start.AddHours(2),
                Status = status,
                TicketPrice = ticketPrice,
                Artist = artist,
                ArtistId = artist?.Id,
                ArtistName = artist != null ? $"{artist.Name} {artist.Surname}" : null
            };
            artist?.Events.Add(ev);
            return ev;
        }

        public static User User(string email = "user@gmail.com") => new()
        {
            Id = Guid.NewGuid(),
            Name = "John",
            Surname = "Doe",
            Email = email,
            ImageURL = "/img/john.png"
        };

        public static Order Order(User user = null, ShippingMethod shipping = ShippingMethod.Pickup) => new()
        {
            Id = Guid.NewGuid(),
            User = user,
            UserId = user?.Id,
            Name = "John",
            Surname = "Doe",
            Email = "user@gmail.com",
            PhoneNumber = "070123456",
            Address = "Partizanska 1",
            City = "Skopje",
            Country = "North Macedonia",
            ShippingMethod = shipping,
            WhenOrdered = DateTime.Now
        };

        public static Ticket Ticket(Event ev, User user, int numTickets = 2) => new()
        {
            Id = Guid.NewGuid(),
            Event = ev,
            EventId = ev?.Id,
            User = user,
            UserId = user?.Id,
            NumTickets = numTickets,
            Price = (ev?.TicketPrice ?? 0) * numTickets,
            WhenBought = DateTime.Now
        };
    }
}
