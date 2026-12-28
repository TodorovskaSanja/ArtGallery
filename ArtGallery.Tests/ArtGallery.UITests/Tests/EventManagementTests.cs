using System.Net;
using Xunit.Abstractions;

namespace ArtGallery.UITests.Tests
{
    // An artist scheduling, editing, and removing their events
    [Collection(UiTestCollection.Name)]
    public class EventManagementTests : UiTestBase
    {
        public EventManagementTests(UiTestApp app, ITestOutputHelper output) : base(app, output) { }

        [Fact]
        public async Task Artist_SchedulesAnEvent_ThroughTheForm()
        {
            var artist = await Api.RegisterArtistAsync();
            var name = "Opening " + ApiSeeder.UniqueWord();
            var start = DateTime.Today.AddDays(10).AddHours(19);
            LogInAs(artist);

            // From the events page, "Schedule new event"
            Driver.Navigate().GoToUrl(App.BaseUrl + "/Events");
            Driver.WaitAndClick(By.CssSelector("a[href='/Events/Create']"));
            Page<EventFormPage>().Fill(name, "New paintings and drawings.", start, durationHours: 3, ticketPrice: 15).Save();

            var details = Page<EventDetailsPage>();
            Assert.Equal(name, details.Name);
            Assert.True(details.IsWaitingForApproval);

            var eventId = Guid.Parse(Driver.Url.Split('/').Last().Split('?')[0]);
            var saved = await Api.GetEventAsync(eventId, artist.Token);
            Assert.Equal(EventStatus.Pending, saved.Status);
            Assert.Equal(start, saved.StartTime);
            Assert.Equal(3, (int)saved.DurationHours);
            Assert.Equal(15, saved.TicketPrice);
        }

        [Fact]
        public async Task TicketPriceField_IsOnlyShownWhenChargingForEntry()
        {
            LogInAs(await Api.RegisterArtistAsync());
            var form = Page<EventFormPage>().OpenCreate();

            Assert.False(form.TicketPriceFieldVisible);     // "Free entry" is the default

            form.ChooseCharge(chargeForEntry: true);
            Assert.True(form.TicketPriceFieldVisible);
            form.TypeTicketPrice(25);

            form.ChooseCharge(chargeForEntry: false);
            Assert.False(form.TicketPriceFieldVisible);
            Assert.Equal("0", form.TicketPriceValue);
        }

        [Fact]
        public async Task Artist_EditsAPendingEvent()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateEventAsync(artist);
            var newName = "Renamed " + ApiSeeder.UniqueWord();
            LogInAs(artist);

            Page<EventDetailsPage>().Open(ev.Id).ClickEdit();
            Page<EventFormPage>().ChangeName(newName).ChangeDuration(4).Save();

            Assert.Equal(newName, Page<EventDetailsPage>().Name);
            var saved = await Api.GetEventAsync(ev.Id, artist.Token);
            Assert.Equal(newName, saved.Name);
            Assert.Equal(4, (int)saved.DurationHours);
        }

        [Fact]
        public async Task Artist_RemovesARejectedEvent()
        {
            var artist = await Api.RegisterArtistAsync();
            var ev = await Api.CreateEventAsync(artist);
            await Api.RejectEventAsync(ev.Id, "No free dates");
            LogInAs(artist);

            var details = Page<EventDetailsPage>().Open(ev.Id);
            Assert.True(details.ShowsRemoveButton);
            details.ClickRemove();
            var delete = Page<DeleteConfirmationPage>();
            Assert.Equal("Delete event", delete.PageHeading);
            delete.Confirm();

            Driver.Wait().Until(d => !d.Url.Contains("/Events/Delete/"));
            Assert.Equal(HttpStatusCode.NotFound, await Api.StatusOfAsync($"api/events/{ev.Id}", artist.Token));
        }
    }
}
