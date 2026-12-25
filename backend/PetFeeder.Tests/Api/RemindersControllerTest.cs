using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Services;

namespace PetFeeder.Tests.Api;

public class RemindersControllerTest : IClassFixture<PetFeederApi>
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 25, 11, 0, 0, TimeSpan.Zero); // 12:00 in Brussels

    private readonly PetFeederApi _api;
    private readonly HttpClient _bob;
    private readonly HttpClient _nancy;
    private readonly string _bobsPhone = $"https://push.test/{Guid.NewGuid()}";
    private readonly string _nancysPhone = $"https://push.test/{Guid.NewGuid()}";

    public RemindersControllerTest(PetFeederApi api)
    {
        _api = api;
        _bob = api.ClientFor(Guid.NewGuid().ToString(), "bob");
        _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");
        api.Clock.Now = Noon;
        api.Push.Result = PushResult.Sent;
    }

    [Fact]
    public async Task Setting_WhenChanged_ThenIsOnlyMine()
    {
        var animal = await AddSharedAnimal();
        Assert.Equal((15, 30), await Setting(_bob, animal));

        Assert.Equal(HttpStatusCode.OK, (await Change(_bob, animal, null, 60)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Change(_bob, animal, 5, null)).StatusCode);

        Assert.Equal((5, null), await Setting(_bob, animal));
        Assert.Equal((15, 30), await Setting(_nancy, animal));
        Assert.Equal(HttpStatusCode.BadRequest, (await Change(_bob, animal, 500, null)).StatusCode);
    }

    [Fact]
    public async Task Setting_WhenNotMyAnimal_ThenReturnsNotFound()
    {
        var animal = await AddAnimal();

        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.GetAsync($"/api/animals/{animal}/reminder")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Change(_nancy, animal, 5, 5)).StatusCode);
    }

    [Fact]
    public async Task Upcoming_WhenItIsTime_ThenIsSentOnce()
    {
        var animal = await AddAnimal();
        await SaveSchedule(animal, Moment("18:00:00"), Moment("18:00:00", "Pâté"), Moment("20:00:00"));
        await SaveDevice(_bob, _bobsPhone);

        Assert.Empty(await SentAt(17, 44, _bobsPhone));
        var sent = Assert.Single(await SentAt(17, 45, _bobsPhone));
        Assert.Equal(("Max krijgt eten om 18:00", "62,5 g Kibble en 62,5 g Pâté"), (sent.Title, sent.Body));
        Assert.Equal(($"/animals/{animal}", $"feeding-{animal}"), (sent.Path, sent.Tag));
        Assert.Empty(await SentAt(17, 46, _bobsPhone));
    }

    [Fact]
    public async Task Overdue_WhenNotFed_ThenTellsEveryoneInTheirLanguage()
    {
        var animal = await AddSharedAnimal();
        await SaveSchedule(animal, Moment("18:00:00", assignedUserId: await Me(_nancy)));
        await SaveDevice(_bob, _bobsPhone);
        await SaveDevice(_nancy, _nancysPhone);
        (await _nancy.PutAsJsonAsync("/api/me", new { displayName = "nancy", language = "English", theme = "System", timeZone = "Europe/Brussels" }))
            .EnsureSuccessStatusCode();

        // In advance only Nancy hears it, because it is her turn.
        Assert.Empty(await SentAt(17, 45, _bobsPhone));
        Assert.Equal("Max gets food at 18:00", Assert.Single(Sent(_nancysPhone)).Title);

        var bobs = Assert.Single(await SentAt(18, 30, _bobsPhone));
        Assert.Equal(("Max is nog niet gevoederd", "62,5 g Kibble, gepland om 18:00. nancy was aan de beurt."), (bobs.Title, bobs.Body));
        var nancys = Sent(_nancysPhone).Last();
        Assert.Equal(("Max has not been fed yet", "62.5 g Kibble, planned at 18:00."), (nancys.Title, nancys.Body));
    }

    [Fact]
    public async Task Overdue_WhenPartlyOrFullyFed_ThenAsksOnlyForTheRest()
    {
        var animal = await AddAnimal();
        await SaveSchedule(animal, Moment("18:00:00"), Moment("18:00:00", "Pâté"));
        await SaveDevice(_bob, _bobsPhone);
        var moments = (await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule")).GetProperty("moments");
        _api.Clock.Now = Brussels(18, 0);
        await Feed(animal, moments.EnumerateArray().Single(m => m.GetProperty("foodType").GetString() == "Kibble"), 62.5);
        await Feed(animal, moments.EnumerateArray().Single(m => m.GetProperty("foodType").GetString() == "Pâté"), 20);

        var sent = Assert.Single(await SentAt(18, 30, _bobsPhone));

        Assert.Equal(("Max kreeg nog niet alles", "42,5 g Pâté, gepland om 18:00."), (sent.Title, sent.Body));
    }

    [Fact]
    public async Task Upcoming_WhenJustAfterMidnight_ThenIsSentTheDayBefore()
    {
        var animal = await AddAnimal();
        await SaveSchedule(animal, Moment("00:05:00"));
        await SaveDevice(_bob, _bobsPhone);

        Assert.Equal("Max krijgt eten om 00:05", Assert.Single(await SentAt(23, 50, _bobsPhone)).Title);
    }

    [Fact]
    public async Task Reminder_WhenTurnedOffOrNoLongerInTheGroup_ThenIsNotSent()
    {
        var animal = await AddSharedAnimal();
        await SaveSchedule(animal, Moment("18:00:00"));
        await SaveDevice(_bob, _bobsPhone);
        await SaveDevice(_nancy, _nancysPhone);
        await Change(_bob, animal, null, null);
        (await _bob.PutAsJsonAsync($"/api/animals/{animal}/group", new { groupId = (Guid?)null })).EnsureSuccessStatusCode();

        Assert.Empty(await SentAt(18, 30, _bobsPhone));
        Assert.Empty(Sent(_nancysPhone));
    }

    [Fact]
    public async Task Device_WhenGone_ThenIsForgotten()
    {
        var animal = await AddAnimal();
        await SaveSchedule(animal, Moment("18:00:00"));
        await SaveDevice(_bob, _bobsPhone);
        _api.Push.Result = PushResult.DeviceGone;

        Assert.Single(await SentAt(17, 45, _bobsPhone));
        Assert.Empty(await SentAt(18, 30, _bobsPhone));

        Assert.Equal(HttpStatusCode.NotFound, (await Test(_bob, _bobsPhone)).StatusCode);
    }

    [Fact]
    public async Task Device_WhenSomeoneElseLogsIn_ThenChangesHands()
    {
        await SaveDevice(_bob, _bobsPhone);
        await SaveDevice(_bob, _bobsPhone);
        Assert.Equal(HttpStatusCode.NoContent, (await Test(_bob, _bobsPhone)).StatusCode);
        Assert.Equal("Meldingen werken", Assert.Single(Sent(_bobsPhone)).Title);

        await SaveDevice(_nancy, _bobsPhone);

        Assert.Equal(HttpStatusCode.NotFound, (await Test(_bob, _bobsPhone)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Forget(_bob, _bobsPhone)).StatusCode); // not Bob's any more
        Assert.Equal(HttpStatusCode.NoContent, (await Test(_nancy, _bobsPhone)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Forget(_nancy, _bobsPhone)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Test(_nancy, _bobsPhone)).StatusCode);
    }

    [Fact]
    public async Task Device_WhenThereAreTooMany_ThenTheOldestMakesRoom()
    {
        var devices = Enumerable.Range(0, PushSubscription.MaxPerUser + 1).Select(i => $"{_bobsPhone}/{i}").ToList();
        foreach (var device in devices)
        {
            await SaveDevice(_bob, device);
            _api.Clock.Now += TimeSpan.FromSeconds(1);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await Test(_bob, devices[0])).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Test(_bob, devices[1])).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Test(_bob, devices[^1])).StatusCode);
    }

    [Fact]
    public async Task Test_WhenThePushServiceRefuses_ThenReturnsBadGateway()
    {
        await SaveDevice(_bob, _bobsPhone);
        _api.Push.Result = PushResult.Failed;

        Assert.Equal(HttpStatusCode.BadGateway, (await Test(_bob, _bobsPhone)).StatusCode);
    }

    [Fact]
    public async Task Device_WhenAddressUnknown_ThenReturnsBadRequest() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Save(_bob, "https://localhost/1")).StatusCode);

    [Fact]
    public async Task Key_WhenAsked_ThenIsThePublicOne() =>
        Assert.Equal("test-key", (await _bob.GetFromJsonAsync<JsonElement>("/api/push-subscriptions/key"))
            .GetProperty("publicKey").GetString());

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = _api.CreateClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync($"/api/animals/{id}/reminder")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Change(anyone, id, 5, 5)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/push-subscriptions/key")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Save(anyone, _bobsPhone)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Forget(anyone, _bobsPhone)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Test(anyone, _bobsPhone)).StatusCode);
    }

    private static DateTimeOffset Brussels(int hour, int minute) => new(2026, 12, 25, hour, minute, 0, TimeSpan.FromHours(1));

    /// <summary>What a device got at this time.</summary>
    private async Task<List<Notification>> SentAt(int hour, int minute, string device)
    {
        var before = Sent(device).Count;
        _api.Clock.Now = Brussels(hour, minute);
        await using var scope = _api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DueReminderService>().SendDueAsync(default);
        return Sent(device).Skip(before).ToList();
    }

    private List<Notification> Sent(string device) =>
        _api.Push.Sent.Where(s => s.Endpoint == device).Select(s => s.Notification).ToList();

    private async Task<Guid> AddAnimal() =>
        (await Read(await _bob.PostAsJsonAsync("/api/animals", new { name = "Max", speciesCode = "dog", sex = "Male" })))
            .GetProperty("id").GetGuid();

    private async Task<Guid> AddSharedAnimal()
    {
        var animal = await AddAnimal();
        var groupId = (await Read(await _bob.PostAsJsonAsync("/api/groups", new { name = "Family" }))).GetProperty("id").GetGuid();
        var token = (await Read(await _bob.PostAsync($"/api/groups/{groupId}/invitations", null))).GetProperty("token").GetString();
        await Read(await _nancy.PostAsJsonAsync("/api/invitations/accept", new { token }));
        (await _bob.PutAsJsonAsync($"/api/animals/{animal}/group", new { groupId })).EnsureSuccessStatusCode();
        return animal;
    }

    private static object Moment(string time, string foodType = "Kibble", Guid? assignedUserId = null) =>
        new { days = Enum.GetNames<DayOfWeek>(), time, foodType, amount = 62.5, unit = "Gram", assignedUserId };

    private async Task SaveSchedule(Guid animal, params object[] moments) =>
        (await _bob.PutAsJsonAsync($"/api/animals/{animal}/schedule", new { moments })).EnsureSuccessStatusCode();

    private async Task Feed(Guid animal, JsonElement moment, double amount) =>
        (await _bob.PostAsJsonAsync($"/api/animals/{animal}/feedings", new
        {
            id = Guid.NewGuid(), kind = "Meal", momentId = moment.GetProperty("id").GetGuid(), plannedDate = "2026-12-25",
            foodType = moment.GetProperty("foodType").GetString(), amount, unit = "Gram", fedAt = _api.Clock.Now
        })).EnsureSuccessStatusCode();

    private static async Task<(int?, int?)> Setting(HttpClient client, Guid animal)
    {
        var setting = await client.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/reminder");
        return (Minutes("minutesBefore"), Minutes("overdueAfterMinutes"));

        int? Minutes(string name) =>
            setting.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetInt32() : null;
    }

    private static Task<HttpResponseMessage> Change(HttpClient client, Guid animal, int? minutesBefore, int? overdueAfterMinutes) =>
        client.PutAsJsonAsync($"/api/animals/{animal}/reminder", new { minutesBefore, overdueAfterMinutes });

    private static async Task SaveDevice(HttpClient client, string endpoint) =>
        Assert.Equal(HttpStatusCode.NoContent, (await Save(client, endpoint)).StatusCode);

    private static Task<HttpResponseMessage> Save(HttpClient client, string endpoint) =>
        client.PutAsJsonAsync("/api/push-subscriptions", new
        {
            endpoint, p256dh = Base64Url.EncodeToString(new byte[65]), auth = Base64Url.EncodeToString(new byte[16])
        });

    private static Task<HttpResponseMessage> Forget(HttpClient client, string endpoint) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/push-subscriptions")
        {
            Content = JsonContent.Create(new { endpoint })
        });

    private static Task<HttpResponseMessage> Test(HttpClient client, string endpoint) =>
        client.PostAsJsonAsync("/api/push-subscriptions/test", new { endpoint });

    private static async Task<Guid> Me(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("id").GetGuid();

    private static async Task<JsonElement> Read(HttpResponseMessage response) =>
        await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
}
