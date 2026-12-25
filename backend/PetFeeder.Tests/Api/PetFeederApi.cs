using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Infrastructure.Push;

namespace PetFeeder.Tests.Api;

/// <summary>The real time, until a test sets it.</summary>
public class TestClock : TimeProvider
{
    public DateTimeOffset? Now { get; set; }

    public override DateTimeOffset GetUtcNow() => Now ?? base.GetUtcNow();
}

/// <summary>Remembers notifications instead of sending them.</summary>
public class FakePush : IPushSender
{
    public string PublicKey => "test-key";
    public IReadOnlyCollection<string> AllowedHosts => ["push.test"];
    public List<(string Endpoint, Notification Notification)> Sent { get; } = [];
    public PushResult Result { get; set; } = PushResult.Sent;

    public Task<PushResult> SendAsync(
        PushSubscription device, Notification notification, CancellationToken cancellationToken)
    {
        Sent.Add((device.Endpoint, notification));
        return Task.FromResult(Result);
    }
}

/// <summary>The real API with its own SQLite file, and tokens signed with a key of the test.</summary>
public class PetFeederApi : WebApplicationFactory<Program>
{
    private const string Issuer = "https://login.test/realms/petfeeder";
    private const string Audience = "petfeeder-api";

    private readonly SymmetricSecurityKey _key = new(Guid.NewGuid().ToByteArray().Concat(Guid.NewGuid().ToByteArray()).ToArray());
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"petfeeder-test-{Guid.NewGuid():N}.db");

    public string PhotoDirectory { get; } = Directory.CreateTempSubdirectory("petfeeder-photos-").FullName;

    public TestClock Clock { get; } = new();
    public FakePush Push { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.UseSetting("ConnectionStrings:Database", $"Data Source={_database}");
        builder.UseSetting("Photos:Directory", PhotoDirectory);
        builder.UseSetting("Auth:Issuer", Issuer);
        builder.UseSetting("Auth:Audience", Audience);
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock)
            .AddSingleton<IPushSender>(Push)
            // A test decides itself when a minute has passed.
            .Remove(services.Single(s => s.ImplementationType == typeof(ReminderClock))));
        builder.ConfigureTestServices(services => services
            .PostConfigure<JwtBearerOptions>(
            JwtBearerDefaults.AuthenticationScheme, options =>
            {
                // Fixed keys instead of a call to the login provider. The other checks stay as configured.
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(_key);
                options.ConfigurationManager =
                    new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            }));
    }

    public HttpClient ClientFor(string subject, string loginName) => ClientWithToken(Token(subject, loginName));

    public HttpClient ClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public string Token(
        string subject, string loginName, string issuer = Issuer, string audience = Audience,
        DateTime? expires = null, SecurityKey? key = null) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = DateTime.UtcNow.AddHours(-2),
            Expires = expires ?? DateTime.UtcNow.AddMinutes(5),
            Claims = new Dictionary<string, object> { ["sub"] = subject, ["preferred_username"] = loginName },
            SigningCredentials = new SigningCredentials(key ?? _key, SecurityAlgorithms.HmacSha256)
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(_database);
        if (Directory.Exists(PhotoDirectory)) Directory.Delete(PhotoDirectory, true);
    }
}
