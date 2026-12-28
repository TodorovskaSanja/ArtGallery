using System.Net;
using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    [Collection(UiTestCollection.Name)]
    public class TicketTests : UiTestBase
    {
        public TicketTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task User_SeesTheirTickets_FromTheMenu_AndOpensOne()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateApprovedEventAsync(artist, ticketPrice: 20);
            var user = await Api.RegisterUserAsync();
            await Api.BuyTicketsAsync(user, ev.Id, numTickets: 2);
            LogInAs(user);

            new NavBar(Driver).OpenTickets();
            var tickets = Page<TicketsPage>();
            Assert.True(tickets.Contains(ev.Name));
            Assert.Equal("Price: €40", tickets.PriceOf(ev.Name));

            tickets.OpenTicket(ev.Name);
            var details = Page<TicketDetailsPage>();
            Assert.Equal(ev.Name, details.EventName);
            Assert.Equal("2", details.NumberOfTickets);
            Assert.Equal("Price: €40", details.PriceText);
        }

        [Fact]
        public async Task User_WithoutTickets_SeesTheEmptyMessage()
        {
            var user = await Api.RegisterUserAsync();
            LogInAs(user);

            var tickets = Page<TicketsPage>().Open(user.ProfileId);

            Assert.True(tickets.ShowsEmptyMessage);
        }

        [Fact]
        public async Task User_CancelsATicket_FromTheTicketPage()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateApprovedEventAsync(artist);
            var user = await Api.RegisterUserAsync();
            var ticket = await Api.BuyTicketsAsync(user, ev.Id);
            LogInAs(user);

            Page<TicketDetailsPage>().Open(ticket.Id).ClickCancel();
            var delete = Page<DeleteConfirmationPage>();
            Assert.Equal("Delete ticket", delete.PageHeading);
            delete.Confirm();

            Driver.WaitForUrlContaining($"/Tickets/Index/{user.ProfileId}");
            Assert.True(Page<TicketsPage>().ShowsEmptyMessage);
            Assert.Equal(HttpStatusCode.NotFound, await Api.StatusOfAsync($"api/tickets/{ticket.Id}", user.Token));
        }

        [Fact]
        public async Task AnotherUser_CantOpenOrCancelSomeoneElsesTicket()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateApprovedEventAsync(artist);
            var owner = await Api.RegisterUserAsync();
            var ticket = await Api.BuyTicketsAsync(owner, ev.Id);
            LogInAs(await Api.RegisterUserAsync());

            // before the fix any logged-in user could delete any ticket by changing the id in the URL
            Driver.Navigate().GoToUrl($"{App.BaseUrl}/Tickets/Delete/{ticket.Id}");
            Assert.DoesNotContain("Delete ticket", Driver.PageSource);
            Driver.Navigate().GoToUrl($"{App.BaseUrl}/Tickets/Details/{ticket.Id}");
            Assert.DoesNotContain("Ticket info", Driver.PageSource);
            Driver.Navigate().GoToUrl($"{App.BaseUrl}/Tickets/Index/{owner.ProfileId}");
            Assert.DoesNotContain(ev.Name, Driver.PageSource);

            Assert.Equal(HttpStatusCode.OK, await Api.StatusOfAsync($"api/tickets/{ticket.Id}", owner.Token));
        }
    }
}
