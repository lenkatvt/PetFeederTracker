namespace PetFeeder.Api.Domain.Reminders;

public interface IReminderRepository
{
    Task<ReminderSetting?> FindSettingAsync(Guid userId, Guid animalId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReminderSetting>> ListSettingsAsync(Guid userId, CancellationToken cancellationToken);

    void Add(ReminderSetting setting);

    Task<PushSubscription?> FindSubscriptionAsync(string endpoint, CancellationToken cancellationToken);

    /// <summary>The oldest first.</summary>
    Task<IReadOnlyList<PushSubscription>> ListSubscriptionsAsync(CancellationToken cancellationToken);

    void Add(PushSubscription subscription);

    void Remove(PushSubscription subscription);

    /// <summary>What was sent for feedings planned since then.</summary>
    Task<IReadOnlySet<SentReminder>> ListSentAsync(DateTime since, CancellationToken cancellationToken);

    void Add(SentReminder sent);

    Task DeleteSentAsync(DateTime before, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
