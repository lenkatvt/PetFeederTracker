using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace PetFeeder.Api.Domain.Groups;

/// <summary>A link that lets anyone who has it join as a member. Only a hash is kept, so the database cannot leak it.</summary>
public class GroupInvitation
{
    public static readonly TimeSpan Validity = TimeSpan.FromDays(7);

    public string TokenHash { get; private set; }
    public Guid GroupId { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    internal GroupInvitation(string tokenHash, Guid groupId, DateTime expiresAt)
    {
        TokenHash = tokenHash;
        GroupId = groupId;
        ExpiresAt = expiresAt;
    }

    public bool IsValidAt(DateTime at) => at < ExpiresAt;

    /// <summary>A fast hash is enough, because the token is random and too long to guess.</summary>
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    internal static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
