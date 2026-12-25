using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Infrastructure.Persistence;

namespace PetFeeder.Tests.Api;

public class FeedingsControllerTest : IClassFixture<PetFeederApi>
{
    private const string Today = "2026-12-25";
    private static readonly DateTimeOffset Noon = new(2026, 12, 25, 11, 0, 0, TimeSpan.Zero); // 12:00 in Brussels

    private readonly PetFeederApi _api;
    private readonly HttpClient _bob;
    private readonly HttpClient _nancy;

    public FeedingsControllerTest(PetFeederApi api)
    {
        _api = api;
        _bob = api.ClientFor(Guid.NewGuid().ToString(), "bob");
        _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");
        api.Clock.Now = Noon;
    }

    private static Dictionary<string, object?> Meal(Guid? moment = null, object? amount = null) => new()
    {
        ["id"] = Guid.NewGuid(), ["kind"] = "Meal", ["momentId"] = moment,
        ["plannedDate"] = moment is null ? null : Today, ["foodType"] = "Kibble", ["amount"] = amount ?? 60,
        ["unit"] = "Gram", ["fedAt"] = Noon
    };

    [Fact]
    public async Task Register_WhenPlanned_ThenCompletesTheMoment()
    {
        var (animal, morning, evening) = await AddAnimalWithSchedule();
        Assert.Equal(("Overdue", "Overdue", "Planned"), await Statuses(_bob, animal));

        var response = await Register(_bob, animal, Meal(morning));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("Planned", "Completed", "Planned"), await Statuses(_bob, animal));
        var day = await Day(_bob, animal);
        Assert.Equal(Today, day.GetProperty("date").GetString());
        Assert.Equal(("2026-12-26", "08:00:00"), (
            day.GetProperty("next").GetProperty("date").GetString(),
            day.GetProperty("next").GetProperty("time").GetString()));
        Assert.Equal((morning, 60m), (
            day.GetProperty("moments")[0].GetProperty("momentId").GetGuid(),
            day.GetProperty("moments")[0].GetProperty("given").GetDecimal()));
        Assert.Equal(evening, day.GetProperty("moments")[1].GetProperty("momentId").GetGuid());
    }

    [Fact]
    public async Task Days_WhenAnotherDate_ThenShowsThatDay()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        await Register(_bob, animal, Meal(morning));

        var yesterday = await Day(_bob, animal, "?date=2026-12-24");

        Assert.Equal("2026-12-24", yesterday.GetProperty("date").GetString());
        Assert.Equal("Overdue", yesterday.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.GetAsync("/api/feeding-days?date=9999-12-31")).StatusCode);
    }

    [Fact]
    public async Task Days_WhenNoSchedule_ThenHasNoStatus()
    {
        var animal = await AddAnimal();

        var day = await Day(_bob, animal);

        Assert.Equal(JsonValueKind.Null, day.GetProperty("status").ValueKind);
        Assert.Equal(JsonValueKind.Null, day.GetProperty("next").ValueKind);
        Assert.Equal(0, day.GetProperty("moments").GetArrayLength());
    }

    [Fact]
    public async Task Register_WhenSentTwice_ThenStoresItOnce()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        var meal = Meal(morning);

        var answers = await Task.WhenAll(Register(_bob, animal, meal), Register(_bob, animal, meal));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.OK, a.StatusCode));
        Assert.Single(await History(_bob, animal));
        var other = await AddAnimal();
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(_bob, other, meal)).StatusCode);
    }

    [Fact]
    public async Task Register_WhenAlreadyFed_ThenWarnsAndTheUserDecides()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        await ShareWithNancy(animal, GroupRole.Member);
        await Register(_nancy, animal, Meal(morning));
        var meal = Meal(morning);

        var warning = await Register(_bob, animal, meal);

        Assert.Equal(HttpStatusCode.Conflict, warning.StatusCode);
        var problem = await warning.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("momentCompleted").GetBoolean());
        Assert.Equal(("nancy", false), (
            problem.GetProperty("previous").GetProperty("byName").GetString(),
            problem.GetProperty("previous").GetProperty("byMe").GetBoolean()));
        Assert.Single(await History(_bob, animal));

        meal["confirmed"] = true;
        Assert.Equal(HttpStatusCode.OK, (await Register(_bob, animal, meal)).StatusCode);
        Assert.Equal(2, (await History(_bob, animal)).Count);
    }

    [Fact]
    public async Task Register_WhenTwoPeopleAtOnce_ThenOneGetsTheWarning()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        await ShareWithNancy(animal, GroupRole.Member);

        var answers = await Task.WhenAll(
            Register(_bob, animal, Meal(morning)), Register(_nancy, animal, Meal(morning)));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
    }

    [Fact]
    public async Task Register_WhenSnack_ThenDoesNotCountOrWarn()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        await Register(_bob, animal, Meal(morning));
        var snack = Meal();
        snack["kind"] = "Snack";

        Assert.Equal(HttpStatusCode.OK, (await Register(_bob, animal, snack)).StatusCode);

        Assert.Equal(60, (await Day(_bob, animal)).GetProperty("moments")[0].GetProperty("given").GetDecimal());
        var planned = Meal(morning);
        planned["kind"] = "Snack";
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(_bob, animal, planned)).StatusCode);
    }

    public static TheoryData<string, object?> Invalid => new()
    {
        { "id", null }, { "id", Guid.Empty }, { "kind", "Feast" }, { "foodType", " " }, { "amount", 0 },
        { "unit", "Piece" }, { "fedAt", null }, { "fedAt", "2026-12-25T12:00:00Z" }, { "fedAt", "0001-01-01T00:00:00Z" },
        { "plannedDate", null }, { "plannedDate", "2026-12-28" }, { "momentId", Guid.NewGuid() }
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Register_WhenInvalid_ThenReturnsBadRequest(string field, object? value)
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        var meal = Meal(morning);
        meal[field] = value;

        Assert.Equal(HttpStatusCode.BadRequest, (await Register(_bob, animal, meal)).StatusCode);
        Assert.Empty(await History(_bob, animal));
    }

    [Fact]
    public async Task Register_WhenScheduleChangedMeanwhile_ThenTheOldMomentStillCounts()
    {
        var (animal, _, evening) = await AddAnimalWithSchedule();
        await SaveSchedule(animal, "19:00:00");
        await SaveSchedule(animal, "18:00:00");

        Assert.Equal(HttpStatusCode.OK, (await Register(_bob, animal, Meal(evening))).StatusCode);

        Assert.Equal("Completed", (await Day(_bob, animal)).GetProperty("moments").EnumerateArray().Last()
            .GetProperty("status").GetString());
    }

    [Fact]
    public async Task History_WhenMany_ThenComesInPagesNewestFirst()
    {
        var animal = await AddAnimal();
        for (var i = 0; i < 21; i++)
        {
            var meal = Meal(amount: i + 1);
            meal["fedAt"] = Noon.AddHours(-2 * i);
            await Register(_bob, animal, meal);
        }

        var first = await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/feedings");
        var second = await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/feedings?page=1");

        Assert.Equal((20, true, 1m), (
            first.GetProperty("feedings").GetArrayLength(), first.GetProperty("hasMore").GetBoolean(),
            first.GetProperty("feedings")[0].GetProperty("amount").GetDecimal()));
        Assert.Equal((1, false, 21m), (
            second.GetProperty("feedings").GetArrayLength(), second.GetProperty("hasMore").GetBoolean(),
            second.GetProperty("feedings")[0].GetProperty("amount").GetDecimal()));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _bob.GetAsync($"/api/animals/{animal}/feedings?page=-1")).StatusCode);
    }

    [Fact]
    public async Task Recent_WhenSeveralAnimals_ThenShowsTheLastFiveIncludingShared()
    {
        var (own, shared, hidden) = (await AddAnimal(), await AddAnimal(), await AddAnimal());
        await ShareWithNancy(shared, GroupRole.Member);
        for (var i = 0; i < 6; i++)
        {
            var meal = Meal(amount: i + 1);
            meal["fedAt"] = Noon.AddHours(-2 * i);
            await Register(_bob, i % 2 == 0 ? own : shared, meal);
        }
        var undone = Meal();
        await Register(_bob, hidden, undone);
        await Undo(_bob, undone);

        var ofBob = await Recent(_bob);
        var ofNancy = await Recent(_nancy);

        Assert.Equal([1, 2, 3, 4, 5], ofBob.Select(f => f.GetProperty("amount").GetDecimal()));
        Assert.Equal([own, shared], ofBob.Take(2).Select(f => f.GetProperty("animalId").GetGuid()));
        Assert.True(ofBob[1].GetProperty("byMe").GetBoolean());
        Assert.Equal([2, 4, 6], ofNancy.Select(f => f.GetProperty("amount").GetDecimal()));
        Assert.Equal(("bob", false, false), (
            ofNancy[0].GetProperty("byName").GetString(), ofNancy[0].GetProperty("byMe").GetBoolean(),
            ofNancy[0].GetProperty("canUndo").GetBoolean()));
    }

    [Fact]
    public async Task Undo_WhenMine_ThenNoLongerCounts()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        var meal = Meal(morning);
        await Register(_bob, animal, meal);

        Assert.Equal(HttpStatusCode.NoContent, (await Undo(_bob, meal)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Undo(_bob, meal)).StatusCode);

        Assert.Empty(await History(_bob, animal));
        Assert.Equal(("Overdue", "Overdue", "Planned"), await Statuses(_bob, animal));
        Assert.Equal(HttpStatusCode.OK, (await Register(_bob, animal, Meal(morning))).StatusCode);
    }

    [Theory]
    [InlineData(GroupRole.Member, HttpStatusCode.Forbidden)]
    [InlineData(GroupRole.Manager, HttpStatusCode.NoContent)]
    public async Task Undo_WhenOfSomeoneElse_ThenTheRoleDecides(GroupRole role, HttpStatusCode expected)
    {
        var animal = await AddAnimal();
        await ShareWithNancy(animal, role);
        var (ofBob, ofNancy) = (Meal(), Meal());
        ofNancy["fedAt"] = Noon.AddHours(-3);
        await Register(_bob, animal, ofBob);
        Assert.Equal(HttpStatusCode.OK, (await Register(_nancy, animal, ofNancy)).StatusCode);

        Assert.Equal(role == GroupRole.Manager, (await History(_nancy, animal))[0].GetProperty("canUndo").GetBoolean());
        Assert.True((await History(_nancy, animal))[1].GetProperty("canUndo").GetBoolean());
        Assert.Equal(expected, (await Undo(_nancy, ofBob)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Undo(_nancy, ofNancy)).StatusCode);
    }

    [Fact]
    public async Task SharedAnimal_WhenGroupLivesElsewhere_ThenUsesTheTimeOfTheGroup()
    {
        var (animal, _, _) = await AddAnimalWithSchedule();
        await ShareWithNancy(animal, GroupRole.Member, "Asia/Tokyo");

        // At noon in Brussels it is 20:00 in Tokyo, so 18:00 is over there too.
        Assert.Equal(("Overdue", "Overdue", "Overdue"), await Statuses(_nancy, animal));
    }

    [Fact]
    public async Task PrivateAnimal_WhenSomeoneElseTries_ThenDoesNotExistForThem()
    {
        var (animal, morning, _) = await AddAnimalWithSchedule();
        var meal = Meal(morning);
        await Register(_bob, animal, meal);

        Assert.Equal(HttpStatusCode.NotFound, (await Register(_nancy, animal, Meal(morning))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.GetAsync($"/api/animals/{animal}/feedings")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Undo(_nancy, meal)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Undo(_nancy, Meal())).StatusCode);
        Assert.Equal(0, (await _nancy.GetFromJsonAsync<JsonElement>("/api/feeding-days")).GetArrayLength());
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = _api.CreateClient();
        var animal = await AddAnimal();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/feeding-days")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync($"/api/animals/{animal}/feedings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Register(anyone, animal, Meal())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/feedings/recent")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Undo(anyone, Meal())).StatusCode);
    }

    private async Task<Guid> AddAnimal()
    {
        var response = await _bob.PostAsJsonAsync("/api/animals", new { name = "Max", speciesCode = "dog", sex = "Male" });
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    /// <summary>An animal that has eaten at 08:00 and 18:00 for a week.</summary>
    private async Task<(Guid Animal, Guid Morning, Guid Evening)> AddAnimalWithSchedule()
    {
        var animal = await AddAnimal();
        _api.Clock.Now = Noon.AddDays(-7);
        var moments = await SaveSchedule(animal, "08:00:00", "18:00:00");
        _api.Clock.Now = Noon;
        return (animal, moments[0], moments[1]);
    }

    private async Task<List<Guid>> SaveSchedule(Guid animal, params string[] times)
    {
        var moments = times.Select(time => new
        {
            days = Enum.GetNames<DayOfWeek>(), time, foodType = "Kibble", amount = 60, unit = "Gram"
        });
        var response = await _bob.PutAsJsonAsync($"/api/animals/{animal}/schedule", new { moments });
        var schedule = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        return schedule.GetProperty("moments").EnumerateArray().Select(m => m.GetProperty("id").GetGuid()).ToList();
    }

    private static Task<HttpResponseMessage> Register(HttpClient client, Guid animal, object feeding) =>
        client.PostAsJsonAsync($"/api/animals/{animal}/feedings", feeding);

    private static Task<HttpResponseMessage> Undo(HttpClient client, Dictionary<string, object?> feeding) =>
        client.DeleteAsync($"/api/feedings/{feeding["id"]}");

    private static async Task<List<JsonElement>> History(HttpClient client, Guid animal) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/feedings"))
            .GetProperty("feedings").EnumerateArray().ToList();

    private static async Task<List<JsonElement>> Recent(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/feedings/recent")).EnumerateArray().ToList();

    private static async Task<JsonElement> Day(HttpClient client, Guid animal, string query = "") =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/feeding-days{query}")).EnumerateArray()
            .Single(d => d.GetProperty("animalId").GetGuid() == animal);

    private static async Task<(string? Day, string? Morning, string? Evening)> Statuses(HttpClient client, Guid animal)
    {
        var day = await Day(client, animal);
        var moments = day.GetProperty("moments");
        return (day.GetProperty("status").GetString(), moments[0].GetProperty("status").GetString(),
            moments[1].GetProperty("status").GetString());
    }

    private async Task ShareWithNancy(Guid animalId, GroupRole role, string timeZone = "Europe/Brussels")
    {
        var nancy = (await _nancy.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("id").GetGuid();
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PetFeederDbContext>();
        var animal = await db.Animals.SingleAsync(a => a.Id == animalId);
        var group = Group.Create("Family", animal.OwnerId, timeZone);
        group.AddMember(nancy, role);
        db.Add(group);
        animal.ShareWith(group.Id);
        await db.SaveChangesAsync();
    }
}
