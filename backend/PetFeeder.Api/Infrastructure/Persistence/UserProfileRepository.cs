using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class UserProfileRepository(PetFeederDbContext db) : IUserProfileRepository
{
    public Task<UserProfile?> FindByIdentityAsync(string identitySubject, CancellationToken cancellationToken) =>
        db.UserProfiles.SingleOrDefaultAsync(u => u.IdentitySubject == identitySubject, cancellationToken);

    public async Task<UserProfile> AddOrGetExistingAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        db.UserProfiles.Add(profile);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return profile;
        }
        catch (DbUpdateException)
        {
            // Two first requests at the same time: the unique index lets only one through.
            db.Entry(profile).State = EntityState.Detached;
            var existing = await FindByIdentityAsync(profile.IdentitySubject, cancellationToken);
            if (existing is null) throw;
            return existing;
        }
    }

    public async Task<IReadOnlyDictionary<Guid, string>> ListNamesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        await db.UserProfiles.Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Language>> ListLanguagesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        await db.UserProfiles.Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Language, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
