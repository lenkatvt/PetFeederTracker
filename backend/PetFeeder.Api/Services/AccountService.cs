using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

/// <summary>Everything the app stores about one user.</summary>
/// <param name="Animals">The user's own animals. Those of others belong to them.</param>
/// <param name="Feedings">Of the user's own animals, and what the user gave or registered for others. Also what was undone.</param>
/// <param name="Photos">The files of the photos, by their id.</param>
public record AccountData(
    UserProfile Profile, IReadOnlyList<VisibleGroup> Groups, IReadOnlyList<Animal> Animals,
    IReadOnlyList<FeedingSchedule> Schedules, IReadOnlyList<FeedingRecord> Feedings,
    IReadOnlyList<ReminderSetting> Reminders, IReadOnlyList<PushSubscription> Devices,
    IReadOnlyDictionary<Guid, byte[]> Photos, DateTime ExportedAt);

/// <summary>The photo of the user, and their rights to take their data with them and to be forgotten.</summary>
public class AccountService(
    ProfileService profiles, IUserProfileRepository users, IAnimalRepository animals, IGroupRepository groups,
    IScheduleRepository schedules, IFeedingRepository feedings, IReminderRepository reminders, IPhotoStore photos,
    TimeProvider time)
{
    /// <summary>The photo of the caller, or of someone in one of their groups.</summary>
    public async Task<Stream> OpenPhotoAsync(CallerIdentity caller, Guid userId, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var isKnown = userId == user.Id
            || (await groups.ListOfAsync(user.Id, cancellationToken)).Any(g => g.RoleOf(userId) is not null);
        var owner = isKnown ? await users.FindAsync(userId, cancellationToken) : null;
        return (owner?.PhotoId is { } photoId ? photos.Open(photoId) : null)
            ?? throw new NotFoundException("This person has no photo.");
    }

    /// <summary>Uses this JPEG, or no photo when it is null.</summary>
    public async Task<UserProfile> ChangePhotoAsync(
        CallerIdentity caller, byte[]? jpeg, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        Guid? photoId = jpeg is null ? null : await photos.SaveAsync(jpeg, cancellationToken);
        var previous = user.ChangePhoto(photoId);
        await users.SaveChangesAsync(cancellationToken);

        // The old file goes last: when saving fails, the user still has their photo.
        DeleteFiles([previous]);
        return user;
    }

    public async Task<AccountData> ExportAsync(CallerIdentity caller, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var now = time.GetUtcNow().UtcDateTime;
        var own = await animals.ListOwnedAsync(user.Id, cancellationToken);
        var files = new Dictionary<Guid, byte[]>();
        foreach (var id in PhotosOf(user, own).OfType<Guid>())
        {
            await using var file = photos.Open(id);
            if (file is null) continue;
            using var copy = new MemoryStream();
            await file.CopyToAsync(copy, cancellationToken);
            files[id] = copy.ToArray();
        }

        return new AccountData(
            user,
            (await groups.ListOfAsync(user.Id, cancellationToken)).Select(g => VisibleGroup.Of(g, user.Id)).ToList(),
            own,
            await schedules.ListBetweenAsync(
                own.Select(a => a.Id).ToList(), DateTime.UnixEpoch, now.AddDays(1), cancellationToken),
            await feedings.ListOfUserAsync(user.Id, cancellationToken),
            await reminders.ListSettingsAsync(user.Id, cancellationToken),
            (await reminders.ListSubscriptionsAsync(cancellationToken)).Where(d => d.UserId == user.Id).ToList(),
            files,
            now);
    }

    /// <summary>
    /// Deletes the user with their animals and photos. What they gave to animals of others stays, without a name.
    /// Fails when a group with other people would have no owner left. The login itself is not ours to delete.
    /// </summary>
    public async Task DeleteAsync(CallerIdentity caller, CancellationToken cancellationToken)
    {
        // Loaded together with nobody else writing, so a group cannot lose its last two owners at once.
        var files = await groups.ExclusivelyAsync(async () =>
        {
            if (await users.FindByIdentityAsync(caller.Subject, cancellationToken) is not { } user) return [];

            foreach (var group in await groups.ListOfAsync(user.Id, cancellationToken))
            {
                if (group.Memberships.Count == 1) groups.Remove(group);
                else group.RemoveMember(user.Id);
            }

            var own = await animals.ListOwnedAsync(user.Id, cancellationToken);
            foreach (var animal in own) animals.Remove(animal);
            users.Remove(user);
            await users.SaveChangesAsync(cancellationToken);
            return PhotosOf(user, own);
        }, cancellationToken);
        DeleteFiles(files);
    }

    private static List<Guid?> PhotosOf(UserProfile user, IReadOnlyCollection<Animal> own) =>
        [user.PhotoId, .. own.Select(a => a.PhotoId)];

    private void DeleteFiles(IEnumerable<Guid?> photoIds)
    {
        foreach (var id in photoIds.OfType<Guid>()) photos.Delete(id);
    }
}
