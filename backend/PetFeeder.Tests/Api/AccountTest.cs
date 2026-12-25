using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Infrastructure.Persistence;
using PetFeeder.Tests.Infrastructure;

namespace PetFeeder.Tests.Api;

/// <summary>The photo of a user, their export, and deleting an account.</summary>
public class AccountTest : IClassFixture<PetFeederApi>
{
    private readonly PetFeederApi _api;
    private readonly HttpClient _bob;
    private readonly HttpClient _nancy;
    private readonly string _bobsLogin = Guid.NewGuid().ToString();

    public AccountTest(PetFeederApi api)
    {
        _api = api;
        _bob = api.ClientFor(_bobsLogin, "bob");
        _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");
    }

    [Fact]
    public async Task Photo_WhenChanged_ThenLosesItsLocationAndReplacesTheOld()
    {
        var first = PhotoFile(await Read(await PutPhoto(_bob, "/api/me/photo")));
        var second = PhotoFile(await Read(await PutPhoto(_bob, "/api/me/photo")));

        Assert.False(File.Exists(first));
        Assert.Equal(TestJpeg.Clean(), await File.ReadAllBytesAsync(second));
        Assert.Equal(TestJpeg.Clean(), await _bob.GetByteArrayAsync($"/api/users/{await Me(_bob)}/photo"));

        var removed = await Read(await _bob.DeleteAsync("/api/me/photo"));
        Assert.Equal(JsonValueKind.Null, removed.GetProperty("photoId").ValueKind);
        Assert.False(File.Exists(second));
        Assert.Equal(HttpStatusCode.NotFound, (await _bob.GetAsync($"/api/users/{await Me(_bob)}/photo")).StatusCode);
    }

    [Fact]
    public async Task Photo_WhenNotAJpeg_ThenIsRefused()
    {
        var content = new ByteArrayContent("<svg/>"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.PutAsync("/api/me/photo", content)).StatusCode);
    }

    [Fact]
    public async Task Photo_ThenIsOnlySeenByPeopleInTheSameGroup()
    {
        var photoId = (await Read(await PutPhoto(_bob, "/api/me/photo"))).GetProperty("photoId").GetGuid();
        var address = $"/api/users/{await Me(_bob)}/photo";
        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.GetAsync(address)).StatusCode);

        await GroupWithNancy();

        Assert.Equal(TestJpeg.Clean(), await _nancy.GetByteArrayAsync(address));
        var members = (await _nancy.GetFromJsonAsync<JsonElement>("/api/groups"))[0].GetProperty("members");
        Assert.Equal(photoId, members[0].GetProperty("photoId").GetGuid());
        Assert.Equal(JsonValueKind.Null, members[1].GetProperty("photoId").ValueKind);
    }

    [Fact]
    public async Task Export_ThenHasEverythingOfMeAndNoNamesOfOthers()
    {
        var group = await GroupWithNancy();
        var max = await AddAnimal(_bob, "Max", group);
        var luna = await AddAnimal(_nancy, "Luna", group);
        await AddAnimal(_nancy, "Secret");
        await PutPhoto(_bob, "/api/me/photo");
        await PutPhoto(_bob, $"/api/animals/{max}/photo");
        await SaveSchedule(max, await Me(_bob));
        var undone = await Feed(_bob, max, "Kibble");
        (await _bob.DeleteAsync($"/api/feedings/{undone}")).EnsureSuccessStatusCode();
        await Feed(_nancy, max, "Tuna");
        await Feed(_bob, luna, "Salmon");
        await Feed(_nancy, luna, "Beef");
        (await _bob.PutAsJsonAsync($"/api/animals/{max}/reminder", new { minutesBefore = 5 })).EnsureSuccessStatusCode();
        await SaveDevice(_bob);

        var text = await _bob.GetStringAsync("/api/me/export");

        var export = JsonDocument.Parse(text).RootElement;
        Assert.Equal((_bobsLogin, "bob"), (export.GetProperty("loginId").GetString(), export.GetProperty("displayName").GetString()));
        var jpeg = "data:image/jpeg;base64," + Convert.ToBase64String(TestJpeg.Clean());
        Assert.Equal(jpeg, export.GetProperty("photo").GetString());
        var animal = Assert.Single(export.GetProperty("animals").EnumerateArray());
        Assert.Equal(("Max", true, jpeg), (animal.GetProperty("name").GetString(),
            animal.GetProperty("isShared").GetBoolean(), animal.GetProperty("photo").GetString()));
        Assert.Equal(4500, animal.GetProperty("weights")[0].GetProperty("grams").GetInt32());
        var moment = animal.GetProperty("schedules")[0].GetProperty("moments")[0];
        Assert.True(moment.GetProperty("assignedToMe").GetBoolean());
        Assert.Equal(7, moment.GetProperty("days").GetArrayLength());
        Assert.Equal(
            [("Kibble", true, true), ("Tuna", false, false), ("Salmon", true, false)],
            export.GetProperty("feedings").EnumerateArray().Select(f => (f.GetProperty("foodType").GetString()!,
                f.GetProperty("givenByMe").GetBoolean(), f.GetProperty("undoneAt").ValueKind != JsonValueKind.Null)));
        Assert.Equal("Owner", export.GetProperty("groups")[0].GetProperty("myRole").GetString());
        Assert.Equal(5, export.GetProperty("reminders")[0].GetProperty("minutesBefore").GetInt32());
        Assert.Equal("push.test", export.GetProperty("devices")[0].GetProperty("pushService").GetString());
        Assert.DoesNotContain("nancy", text);
        Assert.DoesNotContain("Secret", text);
        Assert.DoesNotContain("https://push.test", text);
    }

    [Fact]
    public async Task Delete_ThenForgetsMeAndKeepsWhatOthersNeed()
    {
        var bobId = await Me(_bob);
        var group = await GroupWithNancy();
        (await _bob.PutAsJsonAsync($"/api/groups/{group}/members/{await Me(_nancy)}", new { role = "Owner" })).EnsureSuccessStatusCode();
        await Read(await _bob.PostAsJsonAsync("/api/groups", new { name = "Only me" }));
        var max = await AddAnimal(_bob, "Max", group);
        var luna = await AddAnimal(_nancy, "Luna", group);
        var portrait = PhotoFile(await Read(await PutPhoto(_bob, "/api/me/photo")));
        var photoOfMax = PhotoFile(await Read(await PutPhoto(_bob, $"/api/animals/{max}/photo")));
        await SaveSchedule(max, bobId);
        await SaveSchedule(luna, bobId, _nancy);
        await Feed(_nancy, max, "Tuna");
        await Feed(_bob, luna, "Salmon");
        await Read(await _bob.PutAsJsonAsync($"/api/animals/{luna}/reminder", new { minutesBefore = 5 }));
        await SaveDevice(_bob);

        Assert.Equal(HttpStatusCode.NoContent, (await _bob.DeleteAsync("/api/me")).StatusCode);

        Assert.False(File.Exists(portrait) || File.Exists(photoOfMax));
        await using (var scope = _api.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PetFeederDbContext>();
            Assert.False(await db.UserProfiles.AnyAsync(u => u.Id == bobId));
            Assert.False(await db.Groups.AnyAsync(g => g.Name == "Only me"));
            Assert.False(await db.Animals.AnyAsync(a => a.Id == max));
            Assert.False(await db.Set<WeightMeasurement>().AnyAsync(w => w.AnimalId == max));
            Assert.False(await db.FeedingSchedules.AnyAsync(s => s.AnimalId == max));
            Assert.False(await db.FeedingRecords.AnyAsync(r => r.AnimalId == max));
            Assert.False(await db.ReminderSettings.AnyAsync(r => r.UserId == bobId));
            Assert.False(await db.PushSubscriptions.AnyAsync(s => s.UserId == bobId));
        }

        // Nancy keeps the group and the history of Luna, without Bob's name.
        var members = (await _nancy.GetFromJsonAsync<JsonElement>("/api/groups"))[0].GetProperty("members");
        Assert.Equal("nancy", Assert.Single(members.EnumerateArray()).GetProperty("name").GetString());
        var feeding = (await _nancy.GetFromJsonAsync<JsonElement>($"/api/animals/{luna}/feedings")).GetProperty("feedings")[0];
        Assert.Equal(("Salmon", JsonValueKind.Null), (feeding.GetProperty("foodType").GetString(), feeding.GetProperty("byName").ValueKind));
        var moment = (await _nancy.GetFromJsonAsync<JsonElement>($"/api/animals/{luna}/schedule")).GetProperty("moments")[0];
        Assert.Equal(JsonValueKind.Null, moment.GetProperty("assignedTo").ValueKind);
        Assert.Equal(HttpStatusCode.NoContent, (await _bob.DeleteAsync("/api/me")).StatusCode); // nothing left to do
    }

    [Fact]
    public async Task Delete_WhenAGroupWouldHaveNoOwner_ThenChangesNothing()
    {
        var group = await GroupWithNancy();
        var max = await AddAnimal(_bob, "Max", group);
        var photo = PhotoFile(await Read(await PutPhoto(_bob, "/api/me/photo")));

        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.DeleteAsync("/api/me")).StatusCode);

        Assert.True(File.Exists(photo));
        Assert.Equal(HttpStatusCode.OK, (await _nancy.GetAsync($"/api/animals/{max}")).StatusCode);
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = _api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await PutPhoto(anyone, "/api/me/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.DeleteAsync("/api/me/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync($"/api/users/{Guid.NewGuid()}/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/me/export")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.DeleteAsync("/api/me")).StatusCode);
    }

    private string PhotoFile(JsonElement json) =>
        Path.Combine(_api.PhotoDirectory, $"{json.GetProperty("photoId").GetGuid():N}.jpg");

    private static Task<HttpResponseMessage> PutPhoto(HttpClient client, string address)
    {
        var content = new ByteArrayContent(TestJpeg.WithLocation());
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return client.PutAsync(address, content);
    }

    private async Task<Guid> GroupWithNancy()
    {
        var group = Id(await Read(await _bob.PostAsJsonAsync("/api/groups", new { name = "Family" })));
        var token = (await Read(await _bob.PostAsync($"/api/groups/{group}/invitations", null))).GetProperty("token").GetString();
        await Read(await _nancy.PostAsJsonAsync("/api/invitations/accept", new { token }));
        return group;
    }

    private static async Task<Guid> AddAnimal(HttpClient client, string name, Guid? groupId = null)
    {
        var id = Id(await Read(await client.PostAsJsonAsync(
            "/api/animals", new { name, speciesCode = "cat", sex = "Male", weightGrams = 4500 })));
        if (groupId is not null) await Read(await client.PutAsJsonAsync($"/api/animals/{id}/group", new { groupId }));
        return id;
    }

    private async Task SaveSchedule(Guid animal, Guid assignedUserId, HttpClient? client = null) =>
        await Read(await (client ?? _bob).PutAsJsonAsync($"/api/animals/{animal}/schedule", new
        {
            moments = new[]
            {
                new
                {
                    days = Enum.GetNames<DayOfWeek>(), time = "18:00:00", foodType = "Kibble", amount = 60, unit = "Gram",
                    assignedUserId
                }
            }
        }));

    private static async Task<Guid> Feed(HttpClient client, Guid animal, string foodType) =>
        Id(await Read(await client.PostAsJsonAsync($"/api/animals/{animal}/feedings", new
        {
            id = Guid.NewGuid(), kind = "Snack", foodType, amount = 5, unit = "Gram", fedAt = DateTimeOffset.UtcNow
        })));

    private static async Task SaveDevice(HttpClient client) =>
        (await client.PutAsJsonAsync("/api/push-subscriptions", new
        {
            endpoint = $"https://push.test/{Guid.NewGuid()}", p256dh = Base64Url.EncodeToString(new byte[65]),
            auth = Base64Url.EncodeToString(new byte[16])
        })).EnsureSuccessStatusCode();

    private static async Task<Guid> Me(HttpClient client) => Id(await client.GetFromJsonAsync<JsonElement>("/api/me"));

    private static Guid Id(JsonElement json) => json.GetProperty("id").GetGuid();

    private static async Task<JsonElement> Read(HttpResponseMessage response) =>
        await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
}
