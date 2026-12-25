using System.Buffers.Text;

namespace PetFeeder.Api.Domain.Reminders;

/// <summary>A device on which a user wants notifications. The browser makes the address and the keys.</summary>
public class PushSubscription
{
    public const int EndpointMaxLength = 1000;
    public const int MaxPerUser = 10;

    /// <summary>The secret address of the device at the push service of its browser.</summary>
    public string Endpoint { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>With these keys only the device itself can read a message.</summary>
    public string PublicKey { get; private set; } = "";
    public string AuthSecret { get; private set; } = "";
    public DateTime SavedAt { get; private set; }

    private PushSubscription(string endpoint) => Endpoint = endpoint;

    /// <param name="allowedHosts">
    /// The known push services. The API sends requests to this address, so a free choice
    /// would let a user reach other machines in the network of the server.
    /// </param>
    public static PushSubscription Create(string endpoint, IReadOnlyCollection<string> allowedHosts)
    {
        if (endpoint.Length > EndpointMaxLength
            || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0
            || !allowedHosts.Any(host => Matches(uri.Host, host)))
            throw new DomainRuleException("This push service is not supported.");
        return new PushSubscription(endpoint);
    }

    /// <summary>Also gives the device to someone else, when another user logs in on it.</summary>
    public void Use(Guid userId, string publicKey, string authSecret, DateTime now)
    {
        RequireKey(publicKey, 65);
        RequireKey(authSecret, 16);
        (UserId, PublicKey, AuthSecret, SavedAt) = (userId, publicKey, authSecret, now);
    }

    /// <summary>A host that starts with a dot also stands for everything below it.</summary>
    private static bool Matches(string host, string allowed) => allowed.StartsWith('.')
        ? host.EndsWith(allowed, StringComparison.OrdinalIgnoreCase)
        : host.Equals(allowed, StringComparison.OrdinalIgnoreCase);

    private static void RequireKey(string key, int bytes)
    {
        if (!Base64Url.IsValid(key, out var length) || length != bytes)
            throw new DomainRuleException("The keys of the device are not valid.");
    }
}
