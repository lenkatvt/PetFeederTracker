using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

/// <summary>Who is calling, taken from the token.</summary>
public record CallerIdentity(string Subject, string LoginName);

public record ChangePreferencesCommand(string DisplayName, Language Language, Theme Theme, string TimeZone);

public class ProfileService(IUserProfileRepository profiles)
{
    /// <summary>Returns the profile of the caller, and creates it the first time they use the app.</summary>
    public async Task<UserProfile> GetOrRegisterAsync(CallerIdentity caller, CancellationToken cancellationToken) =>
        await profiles.FindByIdentityAsync(caller.Subject, cancellationToken)
        ?? await profiles.AddOrGetExistingAsync(
            UserProfile.Register(caller.Subject, caller.LoginName), cancellationToken);

    public async Task<UserProfile> ChangePreferencesAsync(
        CallerIdentity caller, ChangePreferencesCommand command, CancellationToken cancellationToken)
    {
        var profile = await GetOrRegisterAsync(caller, cancellationToken);
        profile.ChangePreferences(command.DisplayName, command.Language, command.Theme, command.TimeZone);
        await profiles.SaveChangesAsync(cancellationToken);
        return profile;
    }
}
