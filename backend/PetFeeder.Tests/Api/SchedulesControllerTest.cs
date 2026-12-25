using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Infrastructure.Persistence;

namespace PetFeeder.Tests.Api;

public class SchedulesControllerTest(PetFeederApi api) : IClassFixture<PetFeederApi>
{
    private static readonly string[] Weekend = ["Saturday", "Sunday"];

    private readonly HttpClient _bob = api.ClientFor(Guid.NewGuid().ToString(), "bob");
    private readonly HttpClient _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");

    private static object Moment(
        string time = "08:00:00", object? amount = null, string[]? days = null, string unit = "Gram",
        string foodType = "Kibble") =>
        new { days = days ?? Weekend, time, foodType, amount = amount ?? 62.5, unit, notes = "Warm water" };

    [Fact]
    public async Task Get_WhenNoSchedule_ThenIsEmpty()
    {
        var animal = await AddAnimal(_bob);

        var schedule = await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule");

        Assert.Equal(0, schedule.GetProperty("moments").GetArrayLength());
        Assert.Equal(0, (await _bob.GetFromJsonAsync<JsonElement>("/api/schedules")).GetArrayLength());
    }

    [Fact]
    public async Task Save_WhenValid_ThenReturnsTheMomentsByTime()
    {
        var animal = await AddAnimal(_bob);

        var response = await Save(_bob, animal, Moment("17:30:00"), Moment("08:00:00"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var moments = (await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule")).GetProperty("moments");
        Assert.Equal(["08:00:00", "17:30:00"], Times(moments));
        Assert.Equal(Weekend, moments[0].GetProperty("days").EnumerateArray().Select(d => d.GetString()));
        Assert.Equal(("Kibble", 62.5m, "Gram", "Warm water"),
            (moments[0].GetProperty("foodType").GetString(), moments[0].GetProperty("amount").GetDecimal(),
                moments[0].GetProperty("unit").GetString(), moments[0].GetProperty("notes").GetString()));
    }

    [Fact]
    public async Task Save_WhenChanged_ThenKeepsTheOldVersionForTheHistory()
    {
        var animal = await AddAnimal(_bob);
        await Save(_bob, animal, Moment("08:00:00"));

        await Save(_bob, animal, Moment("09:00:00"));

        await InDatabase(async db =>
        {
            var versions = await db.FeedingSchedules.Include(s => s.Moments)
                .Where(s => s.AnimalId == animal).OrderBy(s => s.ValidFrom).ToListAsync();
            Assert.Equal([new TimeOnly(8, 0), new TimeOnly(9, 0)], versions.Select(v => v.Moments.Single().Time));
            Assert.Equal(versions[1].ValidFrom, versions[0].ValidUntil);
            Assert.Null(versions[1].ValidUntil);
        });
    }

    [Fact]
    public async Task Save_WhenEmpty_ThenEndsTheSchedule()
    {
        var animal = await AddAnimal(_bob);
        await Save(_bob, animal, Moment());

        Assert.Equal(HttpStatusCode.OK, (await Save(_bob, animal)).StatusCode);

        var schedule = await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule");
        Assert.Equal(0, schedule.GetProperty("moments").GetArrayLength());
        await InDatabase(async db => Assert.Equal(1, await db.FeedingSchedules.CountAsync(s => s.AnimalId == animal)));
    }

    [Fact]
    public async Task Save_WhenManyAtOnce_ThenOneVersionIsCurrent()
    {
        var animal = await AddAnimal(_bob);

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Save(_bob, animal, Moment($"0{i}:00:00"))));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.OK, a.StatusCode));
        await InDatabase(async db =>
        {
            Assert.Equal(6, await db.FeedingSchedules.CountAsync(s => s.AnimalId == animal));
            Assert.Equal(1, await db.FeedingSchedules.CountAsync(s => s.AnimalId == animal && s.ValidUntil == null));
        });
    }

    public static TheoryData<object> Invalid =>
    [
        Moment(days: []), Moment(days: ["Someday"]), Moment(amount: 0), Moment(amount: 100_001),
        Moment(unit: "Bucket"), Moment(foodType: " "), Moment(time: "25:00:00"), null!, new { days = Weekend }
    ];

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Save_WhenInvalid_ThenReturnsBadRequestAndKeepsTheOldSchedule(object moment)
    {
        var animal = await AddAnimal(_bob);
        await Save(_bob, animal, Moment("08:00:00"));

        Assert.Equal(HttpStatusCode.BadRequest, (await Save(_bob, animal, Moment("09:00:00"), moment)).StatusCode);

        var schedule = await _bob.GetFromJsonAsync<JsonElement>($"/api/animals/{animal}/schedule");
        Assert.Equal(["08:00:00"], Times(schedule.GetProperty("moments")));
    }

    [Fact]
    public async Task Save_WhenTooManyMoments_ThenReturnsBadRequest()
    {
        var animal = await AddAnimal(_bob);

        var response = await Save(_bob, animal, Enumerable.Repeat(Moment(), 25).ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PrivateAnimal_WhenSomeoneElseTries_ThenDoesNotExistForThem()
    {
        var animal = await AddAnimal(_bob);
        await Save(_bob, animal, Moment());

        Assert.Equal(HttpStatusCode.NotFound, (await _nancy.GetAsync($"/api/animals/{animal}/schedule")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Save(_nancy, animal)).StatusCode);
        Assert.Equal(0, (await _nancy.GetFromJsonAsync<JsonElement>("/api/schedules")).GetArrayLength());
        Assert.Equal(1, (await _bob.GetFromJsonAsync<JsonElement>("/api/schedules")).GetArrayLength());
    }

    [Theory]
    [InlineData(GroupRole.Member, HttpStatusCode.Forbidden)]
    [InlineData(GroupRole.Manager, HttpStatusCode.OK)]
    public async Task SharedAnimal_WhenInTheGroup_ThenTheRoleDecides(GroupRole role, HttpStatusCode save)
    {
        var animal = await AddAnimal(_bob);
        await Save(_bob, animal, Moment());
        await ShareWithNancy(animal, role);

        Assert.Equal(animal, (await _nancy.GetFromJsonAsync<JsonElement>("/api/schedules"))[0].GetProperty("animalId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await _nancy.GetAsync($"/api/animals/{animal}/schedule")).StatusCode);
        Assert.Equal(save, (await Save(_nancy, animal, Moment())).StatusCode);
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = api.CreateClient();
        var animal = await AddAnimal(_bob);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/schedules")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync($"/api/animals/{animal}/schedule")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Save(anyone, animal, Moment())).StatusCode);
    }

    private static async Task<Guid> AddAnimal(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/animals", new { name = "Max", speciesCode = "dog", sex = "Male" });
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> Save(HttpClient client, Guid animal, params object[] moments) =>
        client.PutAsJsonAsync($"/api/animals/{animal}/schedule", new { moments });

    private static IEnumerable<string?> Times(JsonElement moments) =>
        moments.EnumerateArray().Select(m => m.GetProperty("time").GetString());

    private async Task ShareWithNancy(Guid animalId, GroupRole role)
    {
        var nancy = (await _nancy.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("id").GetGuid();
        await InDatabase(async db =>
        {
            var animal = await db.Animals.SingleAsync(a => a.Id == animalId);
            var group = Group.Create("Family", animal.OwnerId, "Europe/Brussels");
            group.AddMember(nancy, role);
            db.Add(group);
            animal.ShareWith(group.Id);
            await db.SaveChangesAsync();
        });
    }

    private async Task InDatabase(Func<PetFeederDbContext, Task> work)
    {
        using var scope = api.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<PetFeederDbContext>());
    }
}
