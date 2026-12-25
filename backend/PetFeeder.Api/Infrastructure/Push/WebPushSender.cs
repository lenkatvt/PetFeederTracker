using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using PetFeeder.Api.Domain.Reminders;
using Subscription = PetFeeder.Api.Domain.Reminders.PushSubscription;

namespace PetFeeder.Api.Infrastructure.Push;

/// <param name="Subject">How a push service can reach whoever runs this server.</param>
/// <param name="Hosts">The push services of the browsers.</param>
public record PushOptions(string Subject, IReadOnlyCollection<string> Hosts);

public sealed class WebPushSender : IPushSender, IDisposable
{
    private readonly PushKeys _keys;
    private readonly string _subject;
    private readonly HttpClient _http;
    private readonly PushServiceClient _client;
    private readonly ILogger<WebPushSender> _logger;

    public string PublicKey { get; }
    public IReadOnlyCollection<string> AllowedHosts { get; }

    public WebPushSender(
        PushKeys keys, PushOptions options, ILogger<WebPushSender> logger, HttpMessageHandler? handler = null)
    {
        PublicKey = keys.PublicKey;
        AllowedHosts = options.Hosts;
        _logger = logger;
        _keys = keys;
        _subject = options.Subject;

        // A redirect could lead to an address that was not checked.
        _http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(15)
        }) { Timeout = TimeSpan.FromSeconds(10) };
        _client = new PushServiceClient(_http) { AutoRetryAfter = false };
    }

    public async Task<PushResult> SendAsync(
        Subscription device, Notification notification, CancellationToken cancellationToken)
    {
        var target = new Lib.Net.Http.WebPush.PushSubscription { Endpoint = device.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, device.PublicKey);
        target.SetKey(PushEncryptionKeyName.Auth, device.AuthSecret);
        var message = new PushMessage(JsonSerializer.Serialize(notification, JsonSerializerOptions.Web))
        {
            // A phone that was off for longer does not need the reminder any more.
            TimeToLive = 60 * 60,
            Urgency = PushMessageUrgency.High
        };

        try
        {
            // Not shared, because two messages can be signed at the same time.
            using var authentication = new VapidAuthentication(_keys.PublicKey, _keys.PrivateKey) { Subject = _subject };
            await _client.RequestPushMessageDeliveryAsync(target, message, authentication, cancellationToken);
            return PushResult.Sent;
        }
        catch (PushServiceClientException exception)
            when (exception.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        {
            return PushResult.DeviceGone;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Without the address, because that is a secret of the device.
            _logger.LogWarning("A push service did not accept a message: {Reason}", exception.Message);
            return PushResult.Failed;
        }
    }

    public void Dispose() => _http.Dispose();
}
