using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Infrastructure.Persistence;
using PetFeeder.Tests.Infrastructure;

namespace PetFeeder.Tests.Api;

public class AnimalsControllerTest(PetFeederApi api) : IClassFixture<PetFeederApi>
{
    private readonly HttpClient _bob = api.ClientFor(Guid.NewGuid().ToString(), "bob");
    private readonly HttpClient _nancy = api.ClientFor(Guid.NewGuid().ToString(), "nancy");

    private static object Max(string name = "Max", string species = "dog", string? birthDate = "2020-05-01",
        int? weightGrams = 29_500) => new
        {
            name, speciesCode = species, birthDate, sex = "Male", colors = "Blond", breed = "Labrador",
            notes = (string?)null, medicalNotes = "Sensitive stomach", weightGrams
        };

    [Fact]
    public async Task Species_WhenListed_ThenHasBothLanguages()
    {
        var species = await _bob.GetFromJsonAsync<JsonElement>("/api/species");

        Assert.Equal(["cat", "chicken", "degu", "dog", "ferret", "hamster", "tortoise", "turtle"],
            species.EnumerateArray().Select(s => s.GetProperty("code").GetString()));
        Assert.Equal("Kat", species[0].GetProperty("name").GetProperty("nl").GetString());
        Assert.Equal("Cat", species[0].GetProperty("name").GetProperty("en").GetString());
    }

    [Theory]
    [InlineData("cat")]
    [InlineData("chicken")]
    [InlineData("degu")]
    [InlineData("dog")]
    [InlineData("ferret")]
    [InlineData("hamster")]
    [InlineData("tortoise")]
    [InlineData("turtle")]
    public async Task SpeciesInfo_WhenOpened_ThenHasAdviceInEverySectionWithSources(string code)
    {
        var info = await _bob.GetFromJsonAsync<JsonElement>($"/api/species/{code}");

        Assert.Equal(code, Text(info, "code"));
        Assert.Matches(@"^\d{4}-\d\d-\d\d$", Text(info, "lastReviewed"));
        Assert.StartsWith("https://", Text(info.GetProperty("sources")[0], "url"));
        foreach (var section in (string[])["general", "feeding", "avoid", "attention", "care"])
        {
            var advice = info.GetProperty("sections").GetProperty(section)[0];
            Assert.NotEmpty(Text(advice.GetProperty("text"), "nl")!);
            Assert.NotEmpty(Text(advice.GetProperty("text"), "en")!);
            Assert.NotEmpty(advice.GetProperty("sourceIds").EnumerateArray());
        }
    }

    [Fact]
    public async Task SpeciesInfo_WhenUnknown_ThenReturnsNotFound() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _bob.GetAsync("/api/species/dragon")).StatusCode);

    [Fact]
    public async Task Add_WhenValid_ThenCanBeFoundByTheOwner()
    {
        var response = await _bob.PostAsJsonAsync("/api/animals", Max());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var animal = await _bob.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal(("Max", "dog", "2020-05-01", "Male", 29_500),
            (Text(animal, "name"), Text(animal, "speciesCode"), Text(animal, "birthDate"), Text(animal, "sex"),
                animal.GetProperty("weightGrams").GetInt32()));
        Assert.Equal((false, true, true), Rights(animal));
    }

    [Fact]
    public async Task List_WhenOthersHaveAnimals_ThenShowsOnlyMineByName()
    {
        await Add(_bob, Max("Zoë"));
        await Add(_bob, Max("anna"));
        await Add(_nancy, Max("Ivy"));

        Assert.Equal(["anna", "Zoë"], await Names(_bob));
    }

    public static TheoryData<object> Invalid =>
    [
        Max(name: ""), Max(name: new string('a', 51)), Max(species: "dragon"), Max(birthDate: "2999-01-01"),
        Max(birthDate: "0020-05-01"),
        Max(weightGrams: 0), new { name = "Max", speciesCode = "dog" }
    ];

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Save_WhenInvalid_ThenReturnsBadRequestAndStoresNothing(object animal)
    {
        var id = await Add(_bob, Max());

        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.PostAsJsonAsync("/api/animals", animal)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _bob.PutAsJsonAsync($"/api/animals/{id}", animal)).StatusCode);

        Assert.Equal(["Max"], await Names(_bob));
    }

    [Fact]
    public async Task Change_WhenWeightDiffers_ThenAddsAMeasurementOnlyThen()
    {
        var id = await Add(_bob, Max(weightGrams: null));

        await _bob.PutAsJsonAsync($"/api/animals/{id}", Max("Maxi", weightGrams: 30_000));
        var response = await _bob.PutAsJsonAsync($"/api/animals/{id}", Max("Maxi", weightGrams: null));

        var animal = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("Maxi", 30_000), (Text(animal, "name"), animal.GetProperty("weightGrams").GetInt32()));
        await InDatabase(async db => Assert.Equal(1, await db.Set<WeightMeasurement>().CountAsync(w => w.AnimalId == id)));
    }

    [Fact]
    public async Task PrivateAnimal_WhenSomeoneElseTries_ThenDoesNotExistForThem()
    {
        var id = await Add(_bob, Max());
        await PutPhoto(_bob, id);

        await AssertEveryAction(_nancy, id, HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound);
        Assert.Equal(["Max"], await Names(_bob));
    }

    [Theory]
    [InlineData(GroupRole.Member, HttpStatusCode.Forbidden)]
    [InlineData(GroupRole.Manager, HttpStatusCode.OK)]
    [InlineData(GroupRole.Owner, HttpStatusCode.OK)]
    public async Task SharedAnimal_WhenInTheGroup_ThenTheRoleDecides(GroupRole role, HttpStatusCode edit)
    {
        var id = await Add(_bob, Max());
        await PutPhoto(_bob, id);
        await ShareWithNancy(id, role);

        Assert.Equal((true, role != GroupRole.Member, false),
            Rights(await _nancy.GetFromJsonAsync<JsonElement>($"/api/animals/{id}")));
        Assert.Equal(["Max"], await Names(_nancy));
        await AssertEveryAction(_nancy, id, HttpStatusCode.OK, edit, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Photo_WhenUploaded_ThenLosesItsLocationAndReplacesTheOld()
    {
        var id = await Add(_bob, Max());
        var first = PhotoFile(await PutPhoto(_bob, id));

        var second = PhotoFile(await PutPhoto(_bob, id));

        Assert.False(File.Exists(first));
        Assert.Equal(TestJpeg.Clean(), await File.ReadAllBytesAsync(second));
        var download = await _bob.GetAsync($"/api/animals/{id}/photo");
        Assert.Equal("image/jpeg", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestJpeg.Clean(), await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Photo_WhenRemoved_ThenIsGone()
    {
        var id = await Add(_bob, Max());
        var file = PhotoFile(await PutPhoto(_bob, id));

        Assert.Equal(HttpStatusCode.OK, (await _bob.DeleteAsync($"/api/animals/{id}/photo")).StatusCode);

        Assert.False(File.Exists(file));
        Assert.Equal(HttpStatusCode.NotFound, (await _bob.GetAsync($"/api/animals/{id}/photo")).StatusCode);
    }

    [Fact]
    public async Task Photo_WhenNotAJpeg_ThenIsRefused()
    {
        var id = await Add(_bob, Max());

        Assert.Equal(HttpStatusCode.BadRequest, (await SendPhoto(_bob, id, "<svg/>"u8.ToArray(), "image/jpeg")).StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType,
            (await SendPhoto(_bob, id, TestJpeg.Clean(), "image/svg+xml")).StatusCode);
    }

    [Fact]
    public async Task Delete_WhenOwner_ThenRemovesEverythingOfTheAnimal()
    {
        var id = await Add(_bob, Max());
        var photo = PhotoFile(await PutPhoto(_bob, id));
        var portion = new Portion("Kibble", 60, FoodUnit.Gram);
        await InDatabase(async db =>
        {
            var owner = (await db.Animals.SingleAsync(a => a.Id == id)).OwnerId;
            var schedule = FeedingSchedule.Start(id, [new(Weekdays.EveryDay, new TimeOnly(8, 0), portion)], DateTime.UtcNow);
            var planned = new PlannedFeeding(schedule.Moments.Single().Id, new DateOnly(2026, 12, 25));
            db.AddRange(schedule, FeedingRecord.Meal(
                Guid.NewGuid(), id, owner, portion, DateTime.UtcNow, DateTime.UtcNow, planned));
            await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.NoContent, (await _bob.DeleteAsync($"/api/animals/{id}")).StatusCode);

        Assert.False(File.Exists(photo));
        Assert.Empty(await Names(_bob));
        await InDatabase(async db => Assert.Equal((0, 0, 0), (
            await db.FeedingSchedules.CountAsync(s => s.AnimalId == id),
            await db.FeedingRecords.CountAsync(r => r.AnimalId == id),
            await db.Set<WeightMeasurement>().CountAsync(w => w.AnimalId == id))));
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var anyone = api.CreateClient();
        var id = await Add(_bob, Max());

        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/species")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/species/dog")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.GetAsync("/api/animals")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.PostAsJsonAsync("/api/animals", Max())).StatusCode);
        await AssertEveryAction(anyone, id, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized);
    }

    private static async Task AssertEveryAction(
        HttpClient client, Guid id, HttpStatusCode view, HttpStatusCode edit, HttpStatusCode delete)
    {
        Assert.Equal(view, (await client.GetAsync($"/api/animals/{id}")).StatusCode);
        Assert.Equal(view, (await client.GetAsync($"/api/animals/{id}/photo")).StatusCode);
        Assert.Equal(edit, (await client.PutAsJsonAsync($"/api/animals/{id}", Max())).StatusCode);
        Assert.Equal(edit, (await SendPhoto(client, id, TestJpeg.Clean(), "image/jpeg")).StatusCode);
        Assert.Equal(edit, (await client.DeleteAsync($"/api/animals/{id}/photo")).StatusCode);
        Assert.Equal(delete, (await client.DeleteAsync($"/api/animals/{id}")).StatusCode);
    }

    private static async Task<Guid> Add(HttpClient client, object animal)
    {
        var response = await client.PostAsJsonAsync("/api/animals", animal);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> SendPhoto(HttpClient client, Guid id, byte[] file, string type)
    {
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue(type);
        return client.PutAsync($"/api/animals/{id}/photo", content);
    }

    private static async Task<Guid> PutPhoto(HttpClient client, Guid id)
    {
        var response = await SendPhoto(client, id, TestJpeg.WithLocation(), "image/jpeg");
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("photoId").GetGuid();
    }

    private string PhotoFile(Guid photoId) => Path.Combine(api.PhotoDirectory, $"{photoId:N}.jpg");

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

    private static async Task<IEnumerable<string?>> Names(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/animals")).EnumerateArray().Select(a => Text(a, "name")).ToList();

    private static string? Text(JsonElement json, string property) => json.GetProperty(property).GetString();

    private static (bool Shared, bool Edit, bool Delete) Rights(JsonElement animal) =>
        (animal.GetProperty("groupId").ValueKind != JsonValueKind.Null, animal.GetProperty("canEdit").GetBoolean(),
            animal.GetProperty("canDelete").GetBoolean());

    private async Task InDatabase(Func<PetFeederDbContext, Task> work)
    {
        using var scope = api.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<PetFeederDbContext>());
    }
}
