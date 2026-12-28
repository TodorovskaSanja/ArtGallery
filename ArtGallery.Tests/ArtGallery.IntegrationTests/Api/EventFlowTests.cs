namespace ArtGallery.IntegrationTests.Api
{
    [Collection(IntegrationTestCollection.Name)]
    public class EventFlowTests
    {
        private readonly ArtGalleryWebFactory _factory;

        public EventFlowTests(ArtGalleryWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ANewEvent_IsPending_AndOnlyVisibleAfterApproval()
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var anonymous = _factory.CreateApiClient();

            var ev = await artist.CreateEventAsync(ticketPrice: 20, durationHours: 3);
            Assert.Equal(EventStatus.Pending, ev.Status);
            Assert.Equal(TimeSpan.FromHours(3), ev.EndTime - ev.StartTime);

            await (await anonymous.GetAsync($"/api/events/{ev.Id}")).AssertStatusAsync(HttpStatusCode.NotFound);
            await (await artist.Client.GetAsync($"/api/events/{ev.Id}")).AssertStatusAsync(HttpStatusCode.OK);

            var pending = await (await admin.Client.GetAsync("/api/events/pending")).ReadJsonAsync<List<EventDto>>();
            Assert.Contains(pending, e => e.Id == ev.Id);

            await (await admin.Client.PostAsync($"/api/events/{ev.Id}/approve", null)).AssertStatusAsync(HttpStatusCode.NoContent);

            var approved = await (await anonymous.GetAsync($"/api/events/{ev.Id}")).ReadJsonAsync<EventDto>();
            Assert.Equal(EventStatus.Approved, approved.Status);
        }

        [Fact]
        public async Task Approving_Twice_Returns409()
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var ev = await artist.CreateEventAsync();
            await admin.Client.PostAsync($"/api/events/{ev.Id}/approve", null);

            var response = await admin.Client.PostAsync($"/api/events/{ev.Id}/approve", null);

            await response.AssertStatusAsync(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task Reject_SavesTheStatusAndComment()
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var ev = await artist.CreateEventAsync();

            var response = await admin.Client.PostJsonAsync($"/api/events/{ev.Id}/reject", new RejectEventDto { Comment = "The gallery is closed that week." });

            await response.AssertStatusAsync(HttpStatusCode.NoContent);
            var saved = await (await artist.Client.GetAsync($"/api/events/{ev.Id}")).ReadJsonAsync<EventDto>();
            Assert.Equal(EventStatus.Rejected, saved.Status);
            Assert.Equal("The gallery is closed that week.", saved.Comment);
        }

        [Fact]
        public async Task Create_InThePast_Returns400()
        {
            var artist = await _factory.RegisterArtistAsync();

            var response = await artist.Client.PostJsonAsync("/api/events", new SaveEventDto
            {
                Name = "Too late",
                Description = "x",
                StartTime = DateTime.Now.AddDays(-1),
                DurationHours = 2,
                TicketPrice = 10
            });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        public async Task Create_WithADurationOutsideOneToTwelveHours_Returns400(int durationHours)
        {
            var artist = await _factory.RegisterArtistAsync();

            var response = await artist.Client.PostJsonAsync("/api/events", new SaveEventDto
            {
                Name = "Wrong length",
                Description = "x",
                StartTime = DateTime.Now.AddDays(5),
                DurationHours = durationHours,
                TicketPrice = 10
            });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task BuyingTickets_TheServerCalculatesThePrice()
        {
            var ev = await CreateApprovedEventAsync(ticketPrice: 15);
            var user = await _factory.RegisterUserAsync();

            var response = await user.Client.PostJsonAsync("/api/tickets", new BuyTicketDto { EventId = ev.Id, NumTickets = 3 });

            await response.AssertStatusAsync(HttpStatusCode.Created);
            var ticket = await response.ReadJsonAsync<TicketDto>();
            Assert.Equal(45, ticket.Price);
            Assert.Equal(ev.Name, ticket.EventName);

            var myTickets = await (await user.Client.GetAsync("/api/tickets")).ReadJsonAsync<List<TicketDto>>();
            Assert.Equal(ticket.Id, Assert.Single(myTickets).Id);
        }

        [Fact]
        public async Task BuyingTickets_ForAPendingEvent_Returns409()
        {
            var artist = await _factory.RegisterArtistAsync();
            var user = await _factory.RegisterUserAsync();
            var ev = await artist.CreateEventAsync();

            var response = await user.Client.PostJsonAsync("/api/tickets", new BuyTicketDto { EventId = ev.Id, NumTickets = 1 });

            await response.AssertStatusAsync(HttpStatusCode.Conflict);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(11)]
        public async Task BuyingTickets_OutsideOneToTen_Returns400(int numTickets)
        {
            var ev = await CreateApprovedEventAsync();
            var user = await _factory.RegisterUserAsync();

            var response = await user.Client.PostJsonAsync("/api/tickets", new BuyTicketDto { EventId = ev.Id, NumTickets = numTickets });

            await response.AssertStatusAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task DeletingAnEvent_AlsoDeletesItsTickets()
        {
            var ev = await CreateApprovedEventAsync();
            var user = await _factory.RegisterUserAsync();
            var admin = await _factory.LoginAdminAsync();
            var ticket = await (await user.Client.PostJsonAsync("/api/tickets", new BuyTicketDto { EventId = ev.Id, NumTickets = 2 })).ReadJsonAsync<TicketDto>();

            await (await admin.Client.DeleteAsync($"/api/events/{ev.Id}")).AssertStatusAsync(HttpStatusCode.NoContent);

            await (await admin.Client.GetAsync($"/api/tickets/{ticket.Id}")).AssertStatusAsync(HttpStatusCode.NotFound);
            var myTickets = await (await user.Client.GetAsync("/api/tickets")).ReadJsonAsync<List<TicketDto>>();
            Assert.Empty(myTickets);
        }

        [Fact]
        public async Task AnotherArtist_CannotEditTheEvent()
        {
            var owner = await _factory.RegisterArtistAsync();
            var other = await _factory.RegisterArtistAsync();
            var ev = await owner.CreateEventAsync();

            var response = await other.Client.PutJsonAsync($"/api/events/{ev.Id}", new SaveEventDto
            {
                Name = "Taken over",
                Description = "x",
                StartTime = DateTime.Now.AddDays(10),
                DurationHours = 1,
                TicketPrice = 1
            });

            await response.AssertStatusAsync(HttpStatusCode.Forbidden);
        }

        private async Task<EventDto> CreateApprovedEventAsync(int ticketPrice = 15)
        {
            var artist = await _factory.RegisterArtistAsync();
            var admin = await _factory.LoginAdminAsync();
            var ev = await artist.CreateEventAsync(ticketPrice);
            await (await admin.Client.PostAsync($"/api/events/{ev.Id}/approve", null)).AssertStatusAsync(HttpStatusCode.NoContent);
            return ev;
        }
    }
}
