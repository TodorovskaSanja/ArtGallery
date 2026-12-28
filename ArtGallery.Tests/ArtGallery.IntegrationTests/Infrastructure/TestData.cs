namespace ArtGallery.IntegrationTests.Infrastructure
{
    // entities with unique values for saving straight to the database
    public static class TestData
    {
        public static Artist Artist(int numFollowers = 0) => new()
        {
            Name = "Seed",
            Surname = "Artist",
            Email = ApiHelpers.UniqueEmail("artist"),
            Biography = "Seeded by the integration tests.",
            ImageURL = Constants.ProfilePicture,
            NumFollowers = numFollowers
        };

        public static User User() => new()
        {
            Name = "Seed",
            Surname = "User",
            Email = ApiHelpers.UniqueEmail("user"),
            ImageURL = Constants.ProfilePicture
        };

        public static Artwork Artwork(
            Artist artist,
            ArtworkStatus status = ArtworkStatus.ForSale,
            int price = 100,
            ArtworkCategory category = ArtworkCategory.Painting,
            string name = null) => new()
        {
            Name = name ?? ApiHelpers.UniqueToken(),
            Artist = artist,
            ArtistName = artist == null ? null : $"{artist.Name} {artist.Surname}",
            Category = category,
            Description = "Seeded by the integration tests.",
            Year = "2026",
            Status = status,
            Price = status == ArtworkStatus.NotForSale ? 0 : price
        };

        public static Event Event(Artist artist, EventStatus status = EventStatus.Approved, DateTime? startTime = null, int ticketPrice = 15)
        {
            var start = startTime ?? DateTime.Now.AddDays(7);
            var duration = TimeSpan.FromHours(2);

            return new Event
            {
                Name = ApiHelpers.UniqueToken(),
                Description = "Seeded by the integration tests.",
                StartTime = start,
                Duration = duration,
                EndTime = start + duration,
                Artist = artist,
                ArtistName = artist == null ? null : $"{artist.Name} {artist.Surname}",
                Status = status,
                TicketPrice = ticketPrice
            };
        }

        public static Order Order(User user, ShippingMethod shippingMethod = ShippingMethod.StandardDelivery) => new()
        {
            User = user,
            Name = "Seed",
            Surname = "User",
            Email = user?.Email ?? ApiHelpers.UniqueEmail("order"),
            PhoneNumber = "070123456",
            Address = "Test street 1",
            City = "Skopje",
            Country = "North Macedonia",
            ShippingMethod = shippingMethod,
            WhenOrdered = DateTime.Now
        };

        public static Ticket Ticket(Event ev, User user, int numTickets = 2) => new()
        {
            Event = ev,
            User = user,
            NumTickets = numTickets,
            Price = (ev?.TicketPrice ?? 0) * numTickets,
            WhenBought = DateTime.Now
        };

        public static CheckoutDto Checkout(ShippingMethod shippingMethod = ShippingMethod.StandardDelivery) => new()
        {
            Name = "Test",
            Surname = "User",
            Email = ApiHelpers.UniqueEmail("checkout"),
            PhoneNumber = "070123456",
            Address = "Test street 1",
            City = "Skopje",
            Country = "North Macedonia",
            ShippingMethod = shippingMethod
        };
    }
}
