using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PetFeeder.Api.Infrastructure.Persistence;

namespace PetFeeder.Tests.Api;

public class MeControllerTest(PetFeederApi api) : IClassFixture<PetFeederApi>
{
    private static readonly object Preferences = new
    {
        displayName = "Bobby", language = "English", theme = "Dark", timeZone = "Europe/Paris"
    };

    private readonly string _subject = Guid.NewGuid().ToString();

    [Fact]
    public async Task Get_WhenFirstVisit_ThenCreatesAProfile()
    {
        var profile = await api.ClientFor(_subject, "bob").GetFromJsonAsync<JsonElement>("/api/me");

        Assert.Equal("bob", profile.GetProperty("displayName").GetString());
        Assert.Equal("Dutch", profile.GetProperty("language").GetString());
        Assert.Equal("System", profile.GetProperty("theme").GetString());
        Assert.Equal("Europe/Brussels", profile.GetProperty("timeZone").GetString());
    }

    [Fact]
    public async Task Get_WhenTwoFirstVisitsAtOnce_ThenCreatesOneProfile()
    {
        var client = api.ClientFor(_subject, "bob");

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => client.GetFromJsonAsync<JsonElement>("/api/me")));

        Assert.Single(answers.Select(a => a.GetProperty("id").GetGuid()).Distinct());
        Assert.Equal(1, await CountProfiles());
    }

    [Fact]
    public async Task Change_WhenValid_ThenIsRememberedForThisUserOnly()
    {
        var other = api.ClientFor(Guid.NewGuid().ToString(), "nancy");
        await other.GetAsync("/api/me");

        var response = await api.ClientFor(_subject, "bob").PutAsJsonAsync("/api/me", Preferences);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await api.ClientFor(_subject, "bob").GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal(("Bobby", "English", "Dark", "Europe/Paris"),
            (stored.GetProperty("displayName").GetString(), stored.GetProperty("language").GetString(),
                stored.GetProperty("theme").GetString(), stored.GetProperty("timeZone").GetString()));
        var untouched = await other.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal("nancy", untouched.GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("""{"displayName":"","language":"English","theme":"Dark","timeZone":"Europe/Paris"}""")]
    [InlineData("""{"displayName":"Bob","theme":"Dark","timeZone":"Europe/Paris"}""")]
    [InlineData("""{"displayName":"Bob","language":"Klingon","theme":"Dark","timeZone":"Europe/Paris"}""")]
    [InlineData("""{"displayName":"Bob","language":1,"theme":"Dark","timeZone":"Europe/Paris"}""")]
    [InlineData("""{"displayName":"Bob","language":"English","theme":"Dark","timeZone":"Mars/Base"}""")]
    public async Task Change_WhenInvalid_ThenReturnsBadRequest(string json)
    {
        var client = api.ClientFor(_subject, "bob");

        var response = await client.PutAsync("/api/me",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task WhenNoToken_ThenReturnsUnauthorized()
    {
        var client = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/me", Preferences)).StatusCode);
    }

    [Theory]
    [InlineData("audience")]
    [InlineData("issuer")]
    [InlineData("expired")]
    [InlineData("signature")]
    public async Task WhenTokenIsNotForThisApi_ThenReturnsUnauthorized(string wrong)
    {
        var token = wrong switch
        {
            "audience" => api.Token(_subject, "bob", audience: "account"),
            "issuer" => api.Token(_subject, "bob", issuer: "https://login.test/realms/other"),
            "expired" => api.Token(_subject, "bob", expires: DateTime.UtcNow.AddHours(-1)),
            _ => api.Token(_subject, "bob", key: new SymmetricSecurityKey(new byte[32]))
        };

        var response = await api.ClientWithToken(token).GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, await CountProfiles());
    }

    private async Task<int> CountProfiles()
    {
        using var scope = api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PetFeederDbContext>()
            .UserProfiles.CountAsync(u => u.IdentitySubject == _subject);
    }
}
