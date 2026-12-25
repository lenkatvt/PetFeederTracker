using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;

namespace PetFeeder.Api.Infrastructure.Push;

/// <summary>The key pair that proves to push services that messages come from this server.</summary>
public record PushKeys(string PublicKey, string PrivateKey)
{
    /// <summary>Makes the keys on the first start. When the file is lost, every device must turn notifications on again.</summary>
    public static PushKeys LoadOrCreate(string path)
    {
        if (File.Exists(path))
        {
            return JsonSerializer.Deserialize<PushKeys>(File.ReadAllText(path))
                ?? throw new InvalidOperationException($"The push keys in {path} are empty.");
        }

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(true);
        var keys = new PushKeys(
            Base64Url.EncodeToString([4, .. parameters.Q.X!, .. parameters.Q.Y!]),
            Base64Url.EncodeToString(parameters.D!));

        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var file = new FileStream(path, options);
        JsonSerializer.Serialize(file, keys);
        return keys;
    }
}
