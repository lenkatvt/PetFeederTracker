using System.Buffers.Binary;
using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Infrastructure.Push;

namespace PetFeeder.Tests.Infrastructure;

public sealed class WebPushSenderTest : IDisposable
{
    private const string Endpoint = "https://push.test/device";
    private static readonly Notification Message = new("Max krijgt eten", "60 g pâté", "/animals/1", "feeding-1");

    private readonly string _directory = Directory.CreateTempSubdirectory("petfeeder-push-").FullName;
    private readonly ECDiffieHellman _device = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(16);

    private string KeyFile => Path.Combine(_directory, "keys.json");

    private sealed class PushService(HttpStatusCode status, bool isDown = false) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public byte[] Body { get; private set; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (isDown) throw new HttpRequestException("No connection.");
            Request = request;
            Body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent("") };
        }
    }

    [Fact]
    public async Task Send_ThenOnlyTheDeviceCanReadIt()
    {
        var service = new PushService(HttpStatusCode.Created);

        Assert.Equal(PushResult.Sent, await Send(service));

        Assert.Equal(Endpoint, service.Request!.RequestUri!.ToString());
        Assert.Equal("3600", Assert.Single(service.Request.Headers.GetValues("TTL")));
        var read = JsonSerializer.Deserialize<Notification>(Decrypt(service.Body), JsonSerializerOptions.Web);
        Assert.Equal(Message, read);
    }

    [Fact]
    public async Task Send_ThenIsSignedWithOurKey()
    {
        var service = new PushService(HttpStatusCode.Created);
        await Send(service);

        var parts = service.Request!.Headers.Authorization!.Parameter!.Split(',', ' ')
            .Where(p => p.Contains('=')).ToDictionary(p => p[..p.IndexOf('=')], p => p[(p.IndexOf('=') + 1)..]);
        var token = parts["t"].Split('.');
        var publicKey = Base64Url.DecodeFromChars(parts["k"]);
        using var key = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = publicKey[1..33], Y = publicKey[33..] }
        });
        Assert.True(key.VerifyData(
            Encoding.ASCII.GetBytes($"{token[0]}.{token[1]}"), Base64Url.DecodeFromChars(token[2]), HashAlgorithmName.SHA256));
        var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(token[1])).RootElement;
        Assert.Equal(("https://push.test", "mailto:test@example.com"),
            (claims.GetProperty("aud").GetString(), claims.GetProperty("sub").GetString()));
        Assert.Equal(PushKeys.LoadOrCreate(KeyFile).PublicKey, parts["k"]);
    }

    [Theory]
    [InlineData(HttpStatusCode.Gone, PushResult.DeviceGone)]
    [InlineData(HttpStatusCode.NotFound, PushResult.DeviceGone)]
    [InlineData(HttpStatusCode.TooManyRequests, PushResult.Failed)]
    [InlineData(HttpStatusCode.InternalServerError, PushResult.Failed)]
    public async Task Send_WhenRefused_ThenTellsWhetherTheDeviceIsGone(HttpStatusCode status, PushResult expected) =>
        Assert.Equal(expected, await Send(new PushService(status)));

    [Fact]
    public async Task Send_WhenNoConnection_ThenFailsQuietly() =>
        Assert.Equal(PushResult.Failed, await Send(new PushService(HttpStatusCode.OK, isDown: true)));

    [Fact]
    public void Keys_WhenLoadedAgain_ThenStayTheSame() =>
        Assert.Equal(PushKeys.LoadOrCreate(KeyFile), PushKeys.LoadOrCreate(KeyFile));

    private async Task<PushResult> Send(PushService service)
    {
        var point = _device.ExportParameters(false).Q;
        var device = PushSubscription.Create(Endpoint, ["push.test"]);
        device.Use(Guid.NewGuid(), Base64Url.EncodeToString([4, .. point.X!, .. point.Y!]),
            Base64Url.EncodeToString(_secret), DateTime.UtcNow);
        using var sender = new WebPushSender(
            PushKeys.LoadOrCreate(KeyFile), new PushOptions("mailto:test@example.com", ["push.test"]),
            NullLogger<WebPushSender>.Instance, service);
        return await sender.SendAsync(device, Message, default);
    }

    /// <summary>What a browser does with a message (RFC 8291 and RFC 8188).</summary>
    private byte[] Decrypt(byte[] body)
    {
        var salt = body[..16];
        Assert.True(BinaryPrimitives.ReadUInt32BigEndian(body.AsSpan(16)) >= body.Length - 86);
        var senderKey = body[21..(21 + body[20])];
        var encrypted = body[(21 + body[20])..];
        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = senderKey[1..33], Y = senderKey[33..] }
        });
        var point = _device.ExportParameters(false).Q;
        var shared = _device.DeriveRawSecretAgreement(sender.PublicKey);
        byte[] info = [.. "WebPush: info\0"u8, 4, .. point.X!, .. point.Y!, .. senderKey];
        var input = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, _secret, info);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        var plain = new byte[encrypted.Length - 16];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, encrypted.AsSpan(..^16), encrypted.AsSpan(^16..), plain);
        return plain[..Array.LastIndexOf(plain, (byte)2)];
    }

    public void Dispose()
    {
        _device.Dispose();
        Directory.Delete(_directory, true);
    }
}
