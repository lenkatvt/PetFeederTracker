using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PetFeeder.Tests.Api;

public class GroupsControllerTest : IClassFixture<PetFeederApi>
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 25, 11, 0, 0, TimeSpan.Zero);

    private readonly PetFeederApi _api;
    private readonly HttpClient _bob;
    private readonly HttpClient _nancy;
    private readonly HttpClient _femke;

    public GroupsControllerTest(PetFeederApi api)
    {
        _api = api;
        _bob = api.ClientFor(Guid.NewGuid().ToString(), "bob");
        _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");
        _femke = api.ClientFor(Guid.NewGuid().ToString(), "femke");
        api.Clock.Now = Noon;
    }

    [Fact]
    public async Task Create_WhenValid_ThenMakesMeOwner()
    {
        var group = await Create(_bob, " Family ");

        Assert.Equal("Family", group.GetProperty("name").GetString());
        Assert.Equal(["bob Owner me"], Members(group));
        Assert.Equal((true, true), Rights(group));
        Assert.Equal(["Family"], await GroupNames(_bob));
        Assert.Empty(await GroupNames(_nancy));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789012345678901234567890123456789012345678901")]
    public async Task Create_WhenNameInvalid_ThenReturnsBadRequest(string name) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.PostAsJsonAsync("/api/groups", new { name })).StatusCode);

    [Fact]
    public async Task Invitation_WhenAccepted_ThenLetsSomeoneInAsMember()
    {
        var group = Id(await Create(_bob));
        var invitation = await Read(await Invite(_bob, group));
        var token = invitation.GetProperty("token").GetString()!;
        Assert.Equal(Noon.AddDays(7), invitation.GetProperty("expiresAt").GetDateTimeOffset());

        var seen = await Read(await Use("view", _nancy, token));
        Assert.Equal((group, "Family", false), (seen.GetProperty("groupId").GetGuid(),
            seen.GetProperty("groupName").GetString(), seen.GetProperty("alreadyMember").GetBoolean()));
        Assert.Empty(await GroupNames(_nancy)); // looking is not joining

        var joined = await Read(await Use("accept", _nancy, token));
        Assert.Equal(["bob Owner", "nancy Member me"], Members(joined));
        Assert.Equal((false, false), Rights(joined));
        Assert.True((await Read(await Use("view", _nancy, token))).GetProperty("alreadyMember").GetBoolean());

        // Several people can use the same link, and twice does no harm.
        await Read(await Use("accept", _nancy, token));
        Assert.Equal(["bob Owner", "femke Member me", "nancy Member"], Members(await Read(await Use("accept", _femke, token))));
    }

    [Fact]
    public async Task Invitation_WhenExpiredWithdrawnOrUnknown_ThenDoesNotWork()
    {
        var group = Id(await Create(_bob));
        var token = await Token(_bob, group);
        var until = (await Get(_bob, group)).GetProperty("invitationsUntil").GetDateTimeOffset();
        Assert.Equal(Noon.AddDays(7), until);

        _api.Clock.Now = until;
        Assert.Equal(HttpStatusCode.NotFound, (await Use("view", _nancy, token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Use("accept", _nancy, token)).StatusCode);

        var next = await Token(_bob, group);
        Assert.Equal(HttpStatusCode.NoContent, (await _bob.DeleteAsync($"/api/groups/{group}/invitations")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Use("accept", _nancy, next)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Use("accept", _nancy, "guess")).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Get(_bob, group)).GetProperty("invitationsUntil").ValueKind);
        Assert.Empty(await GroupNames(_nancy));
    }

    [Theory]
    [InlineData("Member", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("Owner", HttpStatusCode.OK, HttpStatusCode.OK)]
    public async Task Group_WhenInIt_ThenTheRoleDecides(string role, HttpStatusCode invite, HttpStatusCode manage)
    {
        var group = await GroupWithNancy(role);
        await Join(_femke, group);
        var femke = await Me(_femke);

        Assert.Equal(invite, (await Invite(_nancy, group)).StatusCode);
        Assert.Equal(role == "Member", (await Get(_nancy, group)).GetProperty("invitationsUntil").ValueKind == JsonValueKind.Null);
        Assert.Equal(manage, (await Rename(_nancy, group)).StatusCode);
        Assert.Equal(manage, (await ChangeRole(_nancy, group, femke, "Manager")).StatusCode);
        Assert.Equal(Succeeded(manage), (await Remove(_nancy, group, femke)).StatusCode);
        Assert.Equal(Succeeded(invite), (await _nancy.DeleteAsync($"/api/groups/{group}/invitations")).StatusCode);
        Assert.Equal(Succeeded(manage), (await _nancy.DeleteAsync($"/api/groups/{group}")).StatusCode);
    }

    [Fact]
    public async Task Group_WhenNotInIt_ThenDoesNotExist()
    {
        var group = Id(await Create(_bob));
        var animal = await AddAnimal(_nancy);

        Assert.Equal(HttpStatusCode.NotFound, (await Invite(_nancy, group)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Rename(_nancy, group)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ChangeRole(_nancy, group, await Me(_nancy), "Owner")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Remove(_nancy, group, await Me(_bob))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.DeleteAsync($"/api/groups/{group}/invitations")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.DeleteAsync($"/api/groups/{group}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Share(_nancy, animal, group)).StatusCode);
    }

    [Fact]
    public async Task Owner_WhenTheOnlyOne_ThenCannotLeaveOrStepDown()
    {
        var group = await GroupWithNancy("Member");
        var (bob, nancy) = (await Me(_bob), await Me(_nancy));

        Assert.Equal(HttpStatusCode.BadRequest, (await Remove(_bob, group, bob)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeRole(_bob, group, bob, "Member")).StatusCode);

        await Read(await ChangeRole(_bob, group, nancy, "Owner"));
        var changed = await Read(await ChangeRole(_bob, group, bob, "Member"));
        Assert.Equal(["nancy Owner", "bob Member me"], Members(changed));
        Assert.Equal((false, false), Rights(changed));
    }

    [Fact]
    public async Task Owners_WhenBothLeaveAtTheSameTime_ThenOneStays()
    {
        var group = await GroupWithNancy("Owner");
        var (bob, nancy) = (await Me(_bob), await Me(_nancy));

        var answers = await Task.WhenAll(Remove(_bob, group, bob), Remove(_nancy, group, nancy));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.BadRequest], answers.Select(a => a.StatusCode).Order());
    }

    [Fact]
    public async Task Share_WhenMine_ThenTheGroupSeesItUntilItIsPrivateAgain()
    {
        var group = await GroupWithNancy("Member");
        var animal = await AddAnimal(_bob);

        var shared = await Read(await Share(_bob, animal, group));

        Assert.Equal(group, shared.GetProperty("groupId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await _nancy.GetAsync($"/api/animals/{animal}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Share(_nancy, animal, null)).StatusCode);

        await Read(await Share(_bob, animal, null));
        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.GetAsync($"/api/animals/{animal}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Share(_nancy, animal, null)).StatusCode);
    }

    [Fact]
    public async Task Leave_WhenIHaveAnimalsThere_ThenOnlyMineBecomePrivate()
    {
        var group = await GroupWithNancy("Member");
        var (ofBob, ofNancy) = (await AddAnimal(_bob), await AddAnimal(_nancy));
        await Read(await Share(_bob, ofBob, group));
        await Read(await Share(_nancy, ofNancy, group));

        Assert.Equal(HttpStatusCode.NoContent, (await Remove(_nancy, group, await Me(_nancy))).StatusCode);

        Assert.Equal([ofNancy], await Animals(_nancy));
        Assert.Equal([ofBob], await Animals(_bob));
        Assert.Empty(await GroupNames(_nancy));
        Assert.Equal(JsonValueKind.Null,
            (await _nancy.GetFromJsonAsync<JsonElement>($"/api/animals/{ofNancy}")).GetProperty("groupId").ValueKind);
    }

    [Fact]
    public async Task Remove_WhenByAnOwner_ThenOldLinksStopWorking()
    {
        var group = Id(await Create(_bob));
        var token = await Token(_bob, group);
        await Read(await Use("accept", _nancy, token));
        await Read(await Use("accept", _femke, token));

        // Leaving by oneself changes nothing for the others.
        Assert.Equal(HttpStatusCode.NoContent, (await Remove(_femke, group, await Me(_femke))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Use("view", _femke, token)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await Remove(_bob, group, await Me(_nancy))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Use("accept", _nancy, token)).StatusCode);
    }

    [Fact]
    public async Task Delete_WhenThereAreAnimalsAndInvitations_ThenAnimalsStayWithTheirOwners()
    {
        var group = await GroupWithNancy("Member");
        var token = await Token(_bob, group);
        var (ofBob, ofNancy) = (await AddAnimal(_bob), await AddAnimal(_nancy));
        await Read(await Share(_bob, ofBob, group));
        await Read(await Share(_nancy, ofNancy, group));

        Assert.Equal(HttpStatusCode.NoContent, (await _bob.DeleteAsync($"/api/groups/{group}")).StatusCode);

        Assert.Equal([ofBob], await Animals(_bob));
        Assert.Equal([ofNancy], await Animals(_nancy));
        Assert.Empty(await GroupNames(_nancy));
        Assert.Equal(HttpStatusCode.NotFound, (await Use("accept", _femke, token)).StatusCode);
    }

    [Fact]
    public async Task Assign_WhenInTheGroup_ThenShowsWhoseTurnItIsUntilTheyLeave()
    {
        var group = await GroupWithNancy("Member");
        var animal = await AddAnimal(_bob);
        var (nancy, femke) = (await Me(_nancy), await Me(_femke));
        Assert.Equal(HttpStatusCode.BadRequest, (await SaveSchedule(animal, nancy)).StatusCode); // still private
        await Read(await Share(_bob, animal, group));
        Assert.Equal(HttpStatusCode.BadRequest, (await SaveSchedule(animal, femke)).StatusCode);

        var saved = await Read(await SaveSchedule(animal, nancy));

        Assert.Equal("nancy", Assignee(saved));
        Assert.Equal("nancy", Assignee((await _bob.GetFromJsonAsync<JsonElement>("/api/schedules"))[0]));
        Assert.Equal("nancy", Assignee((await _nancy.GetFromJsonAsync<JsonElement>("/api/feeding-days"))[0]));

        await Remove(_nancy, group, nancy);
        Assert.Null(Assignee(await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule")));
        Assert.Null(Assignee((await _bob.GetFromJsonAsync<JsonElement>("/api/feeding-days"))[0]));
    }

    [Theory]
    [InlineData("Meal")]
    [InlineData("Snack")]
    public async Task Feeding_WhenSomeoneElseGaveIt_ThenShowsBothAndEitherMayUndo(string kind)
    {
        var group = await GroupWithNancy("Member");
        await Join(_femke, group);
        var animal = await AddAnimal(_bob);
        await Read(await Share(_bob, animal, group));
        var (byNancy, again) = (Feeding(kind, await Me(_femke)), Feeding(kind, await Me(_femke)));

        var registered = await Read(await Register(_nancy, animal, byNancy));

        Assert.Equal(("femke", false, true, "nancy"), Who(registered));
        Assert.Equal(("femke", false, true, "nancy"), Who(await Read(await Register(_nancy, animal, byNancy)))); // sent twice
        Assert.Equal(HttpStatusCode.NoContent, (await _nancy.DeleteAsync($"/api/feedings/{byNancy["id"]}")).StatusCode);

        await Read(await Register(_nancy, animal, again));
        var recent = await _femke.GetFromJsonAsync<JsonElement>("/api/feedings/recent");
        Assert.Equal(("femke", true, true, "nancy"), Who(recent[0]));
        Assert.Equal(HttpStatusCode.NoContent, (await _femke.DeleteAsync($"/api/feedings/{again["id"]}")).StatusCode);
    }

    [Fact]
    public async Task Feeding_WhenGivenByAnOutsider_ThenReturnsBadRequest()
    {
        var animal = await AddAnimal(_bob);

        Assert.Equal(HttpStatusCode.BadRequest, (await Register(_bob, animal, Feeding("Meal", await Me(_nancy)))).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Read(await Register(_bob, animal, Feeding("Meal", await Me(_bob)))))
            .GetProperty("registeredByName").ValueKind);
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = _api.CreateClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/groups")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.PostAsJsonAsync("/api/groups", new { name = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Rename(anyone, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.DeleteAsync($"/api/groups/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ChangeRole(anyone, id, id, "Owner")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Remove(anyone, id, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Invite(anyone, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.DeleteAsync($"/api/groups/{id}/invitations")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Use("view", anyone, "x")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Use("accept", anyone, "x")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Share(anyone, id, id)).StatusCode);
    }

    private static HttpStatusCode Succeeded(HttpStatusCode status) =>
        status == HttpStatusCode.OK ? HttpStatusCode.NoContent : status;

    private static async Task<JsonElement> Read(HttpResponseMessage response) =>
        await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Create(HttpClient client, string name = "Family") =>
        await Read(await client.PostAsJsonAsync("/api/groups", new { name }));

    private async Task<Guid> GroupWithNancy(string role)
    {
        var group = Id(await Create(_bob));
        await Join(_nancy, group);
        await Read(await ChangeRole(_bob, group, await Me(_nancy), role));
        return group;
    }

    private async Task Join(HttpClient client, Guid group) =>
        await Read(await Use("accept", client, await Token(_bob, group)));

    private static Task<HttpResponseMessage> Invite(HttpClient client, Guid group) =>
        client.PostAsync($"/api/groups/{group}/invitations", null);

    private static async Task<string> Token(HttpClient client, Guid group) =>
        (await Read(await Invite(client, group))).GetProperty("token").GetString()!;

    private static Task<HttpResponseMessage> Use(string action, HttpClient client, string token) =>
        client.PostAsJsonAsync($"/api/invitations/{action}", new { token });

    private static Task<HttpResponseMessage> Rename(HttpClient client, Guid group) =>
        client.PutAsJsonAsync($"/api/groups/{group}", new { name = "Teunis" });

    private static Task<HttpResponseMessage> ChangeRole(HttpClient client, Guid group, Guid user, string role) =>
        client.PutAsJsonAsync($"/api/groups/{group}/members/{user}", new { role });

    private static Task<HttpResponseMessage> Remove(HttpClient client, Guid group, Guid user) =>
        client.DeleteAsync($"/api/groups/{group}/members/{user}");

    private static Task<HttpResponseMessage> Share(HttpClient client, Guid animal, Guid? groupId) =>
        client.PutAsJsonAsync($"/api/animals/{animal}/group", new { groupId });

    private Task<HttpResponseMessage> SaveSchedule(Guid animal, Guid assignedUserId) =>
        _bob.PutAsJsonAsync($"/api/animals/{animal}/schedule", new
        {
            moments = new[]
            {
                new
                {
                    days = Enum.GetNames<DayOfWeek>(), time = "18:00:00", foodType = "Kibble", amount = 60,
                    unit = "Gram", assignedUserId
                }
            }
        });

    private static Dictionary<string, object?> Feeding(string kind, Guid fedByUserId) => new()
    {
        ["id"] = Guid.NewGuid(), ["kind"] = kind, ["foodType"] = "Kibble", ["amount"] = 60, ["unit"] = "Gram",
        ["fedAt"] = Noon, ["fedByUserId"] = fedByUserId
    };

    private static Task<HttpResponseMessage> Register(HttpClient client, Guid animal, Dictionary<string, object?> feeding) =>
        client.PostAsJsonAsync($"/api/animals/{animal}/feedings", feeding);

    private static async Task<Guid> AddAnimal(HttpClient client) =>
        Id(await Read(await client.PostAsJsonAsync("/api/animals", new { name = "Max", speciesCode = "dog", sex = "Male" })));

    private static async Task<Guid> Me(HttpClient client) => Id(await client.GetFromJsonAsync<JsonElement>("/api/me"));

    private static Guid Id(JsonElement json) => json.GetProperty("id").GetGuid();

    private static async Task<JsonElement> Get(HttpClient client, Guid group) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/groups")).EnumerateArray().Single(g => Id(g) == group);

    private static async Task<List<string?>> GroupNames(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/groups")).EnumerateArray()
            .Select(g => g.GetProperty("name").GetString()).ToList();

    private static async Task<List<Guid>> Animals(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/animals")).EnumerateArray().Select(Id).ToList();

    private static IEnumerable<string> Members(JsonElement group) =>
        group.GetProperty("members").EnumerateArray().Select(m =>
            $"{m.GetProperty("name").GetString()} {m.GetProperty("role").GetString()}{(m.GetProperty("isMe").GetBoolean() ? " me" : "")}");

    private static (bool Invite, bool Manage) Rights(JsonElement group) =>
        (group.GetProperty("canInvite").GetBoolean(), group.GetProperty("canManage").GetBoolean());

    private static string? Assignee(JsonElement json)
    {
        var assigned = json.GetProperty("moments")[0].GetProperty("assignedTo");
        return assigned.ValueKind == JsonValueKind.Null ? null : assigned.GetProperty("name").GetString();
    }

    private static (string?, bool, bool, string?) Who(JsonElement feeding) =>
        (feeding.GetProperty("byName").GetString(), feeding.GetProperty("byMe").GetBoolean(),
            feeding.GetProperty("canUndo").GetBoolean(), feeding.GetProperty("registeredByName").GetString());
}
