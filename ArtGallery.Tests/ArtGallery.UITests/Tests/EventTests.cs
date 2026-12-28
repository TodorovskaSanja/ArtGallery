using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class EventTests : UiTestBase
    {
        public EventTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Admin_ApprovesAPendingEvent_ThroughTheConfirmationDialog()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateEventAsync(artist);
            LogInAsAdmin();

            var page = Page<EventDetailsPage>().Open(ev.Id);
            Assert.True(page.ShowsApproveAndDeny);
            page.Approve();

            Assert.True(Page<EventDetailsPage>().ShowsButton("Upcoming event"));
            Assert.Equal(EventStatus.Approved, (await Api.GetEventAsync(ev.Id, artist.Token)).Status);
        }

        [Fact]
        public async Task Admin_RejectsAnEvent_WithAComment()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateEventAsync(artist);
            LogInAsAdmin();

            Page<EventDetailsPage>().Open(ev.Id).Deny("The gallery is closed that week");

            Assert.True(Page<EventDetailsPage>().ShowsButton("Cancelled"));
            var saved = await Api.GetEventAsync(ev.Id, artist.Token);
            Assert.Equal(EventStatus.Rejected, saved.Status);
            Assert.Equal("The gallery is closed that week", saved.Comment);
        }

        [Fact]
        public async Task Artist_SeesTheirPendingEvent_AsWaitingForApproval()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateEventAsync(artist);
            LogInAs(artist);

            var page = Page<EventDetailsPage>().Open(ev.Id);

            Assert.True(page.IsWaitingForApproval);
            Assert.False(page.ShowsApproveAndDeny);
        }

        [Fact]
        public async Task User_BuysTickets_AndThePriceFollowsTheNumberOfTickets()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateApprovedEventAsync(artist, ticketPrice: 20);
            LogInAs(await Api.RegisterUserAsync());

            Page<EventDetailsPage>().Open(ev.Id).ClickBuyTickets();
            var tickets = Page<BuyTicketsPage>();
            Assert.Equal("€20", tickets.PriceText);
            tickets.SetNumberOfTickets(3);
            Assert.Equal("€60", tickets.PriceText);
            tickets.PayWithCard();

            Driver.WaitForUrlContaining("/Tickets/Details/");
            Assert.True(tickets.PageContains("Price: €60"));
            Assert.True(tickets.PageContains(ev.Name));
        }

        [Fact]
        public async Task ApprovedEvent_IsListedOnTheEventsPage()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateApprovedEventAsync(artist);

            Driver.Navigate().GoToUrl(App.BaseUrl + "/Events");

            Assert.Contains(ev.Name, Driver.PageSource);
        }
    }
}
