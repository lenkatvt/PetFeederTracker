namespace PetFeeder.Api.Domain.Users;

public interface IUserProfileRepository
{
    Task<UserProfile?> FindByIdentityAsync(string identitySubject, CancellationToken cancellationToken);

    /// <summary>Stores the profile, or returns the one another request stored first for the same identity.</summary>
    Task<UserProfile> AddOrGetExistingAsync(UserProfile profile, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> ListNamesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, Language>> ListLanguagesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
