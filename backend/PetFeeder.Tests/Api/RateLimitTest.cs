using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PetFeeder.Tests.Api;

public class RateLimitTest(PetFeederApi api) : IClassFixture<PetFeederApi>
{
    [Fact]
    public async Task WhenOneUserAsksTooMuch_ThenOnlyThatUserHasToWait()
    {
        await using var strict = api.WithWebHostBuilder(b => b.UseSetting("RateLimit:RequestsPerMinute", "2"));
        var (bob, nancy) = (Client(strict, "bob"), Client(strict, "nancy"));

        await bob.GetAsync("/api/species");
        Assert.Equal(HttpStatusCode.OK, (await bob.GetAsync("/api/species")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await bob.GetAsync("/api/species")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nancy.GetAsync("/api/species")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await strict.CreateClient().GetAsync("/api/species")).StatusCode);
    }

    private HttpClient Client(WebApplicationFactory<Program> strict, string name)
    {
        var client = strict.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", api.Token(Guid.NewGuid().ToString(), name));
        return client;
    }
}
