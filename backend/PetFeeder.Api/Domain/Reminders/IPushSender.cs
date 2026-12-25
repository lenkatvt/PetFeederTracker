namespace PetFeeder.Api.Domain.Reminders;

/// <param name="Path">The page of the app that opens.</param>
/// <param name="Tag">A newer notification with the same tag replaces the older one.</param>
public record Notification(string Title, string Body, string Path, string Tag);

public enum PushResult { Sent, Failed, DeviceGone }

public interface IPushSender
{
    /// <summary>The public key with which a browser recognises this server.</summary>
    string PublicKey { get; }

    /// <summary>The push services that may be used.</summary>
    IReadOnlyCollection<string> AllowedHosts { get; }

    /// <summary>Does not throw when the push service refuses or cannot be reached.</summary>
    Task<PushResult> SendAsync(
        PushSubscription device, Notification notification, CancellationToken cancellationToken);
}
