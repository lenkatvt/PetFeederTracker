using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

public record DeviceKeys(string Endpoint, string PublicKey, string AuthSecret);

/// <summary>What users choose about reminders, and on which devices they get them.</summary>
public class ReminderService(
    ProfileService profiles, AnimalService animals, IReminderRepository reminders, IPushSender push, TimeProvider time)
{
    public string PublicKey => push.PublicKey;

    public async Task<ReminderSetting> GetSettingAsync(
        CallerIdentity caller, Guid animalId, CancellationToken cancellationToken)
    {
        var userId = (await animals.GetAsync(caller, animalId, cancellationToken)).UserId;
        return await reminders.FindSettingAsync(userId, animalId, cancellationToken)
            ?? new ReminderSetting(userId, animalId);
    }

    public async Task<ReminderSetting> ChangeSettingAsync(
        CallerIdentity caller, Guid animalId, int? minutesBefore, int? overdueAfterMinutes,
        CancellationToken cancellationToken)
    {
        var userId = (await animals.GetAsync(caller, animalId, cancellationToken)).UserId;
        var setting = await reminders.FindSettingAsync(userId, animalId, cancellationToken);
        if (setting is null)
        {
            setting = new ReminderSetting(userId, animalId);
            reminders.Add(setting);
        }

        setting.Change(minutesBefore, overdueAfterMinutes);
        await reminders.SaveChangesAsync(cancellationToken);
        return setting;
    }

    public async Task SaveDeviceAsync(
        CallerIdentity caller, DeviceKeys keys, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var device = await reminders.FindSubscriptionAsync(keys.Endpoint, cancellationToken);
        var isNew = device is null;
        device ??= PushSubscription.Create(keys.Endpoint, push.AllowedHosts);
        device.Use(user.Id, keys.PublicKey, keys.AuthSecret, time.GetUtcNow().UtcDateTime);

        // Browsers sometimes forget a device without telling, so the oldest makes room.
        var others = (await reminders.ListSubscriptionsAsync(cancellationToken))
            .Where(d => d.UserId == user.Id && d.Endpoint != device.Endpoint).ToList();
        foreach (var old in others.SkipLast(PushSubscription.MaxPerUser - 1)) reminders.Remove(old);

        if (isNew) reminders.Add(device);
        await reminders.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Does nothing when the device is unknown, or belongs to someone else.</summary>
    public async Task ForgetDeviceAsync(CallerIdentity caller, string endpoint, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        if (await FindDeviceAsync(user, endpoint, cancellationToken) is not { } device) return;
        reminders.Remove(device);
        await reminders.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Returns whether the push service accepted the message.</summary>
    public async Task<bool> SendTestAsync(
        CallerIdentity caller, string endpoint, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var device = await FindDeviceAsync(user, endpoint, cancellationToken)
            ?? throw new NotFoundException("This device gets no notifications.");
        return await push.SendAsync(device, ReminderText.Test(user.Language), cancellationToken) == PushResult.Sent;
    }

    private async Task<PushSubscription?> FindDeviceAsync(
        UserProfile user, string endpoint, CancellationToken cancellationToken) =>
        await reminders.FindSubscriptionAsync(endpoint, cancellationToken) is { } device && device.UserId == user.Id
            ? device
            : null;
}

/// <summary>Sends the reminders of this minute to everyone who wants them.</summary>
public class DueReminderService(
    IReminderRepository reminders, IAnimalRepository animals, IUserProfileRepository users, FeedingDayReader days,
    IPushSender push, TimeProvider time)
{
    public async Task SendDueAsync(CancellationToken cancellationToken)
    {
        var devices = (await reminders.ListSubscriptionsAsync(cancellationToken)).ToLookup(d => d.UserId);
        if (devices.Count == 0) return;

        var now = time.GetUtcNow().UtcDateTime;
        await reminders.DeleteSentAsync(now.AddDays(-3), cancellationToken);
        var sent = await reminders.ListSentAsync(now.AddDays(-3), cancellationToken);

        var visible = new Dictionary<Guid, IReadOnlyList<VisibleAnimal>>();
        foreach (var user in devices) visible[user.Key] = await animals.ListVisibleAsync(user.Key, cancellationToken);
        var animalIds = visible.Values.SelectMany(list => list).Select(v => v.Animal.Id).Distinct().ToList();
        var moments = await ListMomentsAsync(animalIds, now, cancellationToken);
        var people = await animals.ListPeopleAsync(animalIds, cancellationToken);
        var languages = await users.ListLanguagesAsync(visible.Keys, cancellationToken);

        foreach (var (userId, list) in visible)
        {
            var settings = (await reminders.ListSettingsAsync(userId, cancellationToken)).ToDictionary(s => s.AnimalId);
            foreach (var animal in list.Select(v => v.Animal))
            {
                var setting = settings.GetValueOrDefault(animal.Id) ?? new ReminderSetting(userId, animal.Id);
                var due = moments[animal.Id]
                    .Select(m => (Moment: m, Kind: setting.DueAt(m, AssignedTo(m), now)))
                    .Where(d => d.Kind is not null)
                    .GroupBy(d => new SentReminder(userId, animal.Id, d.Moment.PlannedAt, d.Kind!.Value), d => d.Moment)
                    .Where(d => !sent.Contains(d.Key));

                foreach (var reminder in due)
                {
                    // Saved first: after a crash one reminder is missing, instead of coming back every minute.
                    reminders.Add(reminder.Key);
                    await reminders.SaveChangesAsync(cancellationToken);
                    await SendAsync(
                        devices[userId],
                        ReminderText.For(
                            languages[userId], animal, reminder.ToList(), reminder.Key.Kind, NameOfOther(reminder)),
                        cancellationToken);
                }

                // Someone who no longer looks after the animal does not count as assigned.
                Guid? AssignedTo(DayMoment moment) =>
                    moment.Moment.AssignedUserId is { } id && people[animal.Id].ContainsKey(id) ? id : null;

                string? NameOfOther(IEnumerable<DayMoment> missed)
                {
                    var assigned = missed.Select(AssignedTo).Distinct().ToList();
                    return assigned is [{ } id] && id != userId ? people[animal.Id][id] : null;
                }
            }
        }
    }

    /// <summary>With the days around it, because a reminder can fall on another day than the feeding.</summary>
    private async Task<ILookup<Guid, DayMoment>> ListMomentsAsync(
        IReadOnlyCollection<Guid> animalIds, DateTime now, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now);
        var found = new List<(Guid AnimalId, DayMoment Moment)>();
        foreach (var date in new[] { today.AddDays(-1), today, today.AddDays(1) })
        {
            foreach (var (animalId, day) in await days.ListAsync(animalIds, date, cancellationToken))
                found.AddRange(day.Moments.Select(m => (animalId, m)));
        }

        return found.ToLookup(f => f.AnimalId, f => f.Moment);
    }

    private async Task SendAsync(
        IEnumerable<PushSubscription> devices, Notification notification, CancellationToken cancellationToken)
    {
        foreach (var device in devices)
        {
            if (await push.SendAsync(device, notification, cancellationToken) == PushResult.DeviceGone)
                reminders.Remove(device);
        }

        await reminders.SaveChangesAsync(cancellationToken);
    }
}
