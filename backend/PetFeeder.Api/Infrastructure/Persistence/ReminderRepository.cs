using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Reminders;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class ReminderRepository(PetFeederDbContext db) : IReminderRepository
{
    public Task<ReminderSetting?> FindSettingAsync(
        Guid userId, Guid animalId, CancellationToken cancellationToken) =>
        db.ReminderSettings.SingleOrDefaultAsync(
            s => s.UserId == userId && s.AnimalId == animalId, cancellationToken);

    public async Task<IReadOnlyList<ReminderSetting>> ListSettingsAsync(
        Guid userId, CancellationToken cancellationToken) =>
        await db.ReminderSettings.Where(s => s.UserId == userId).ToListAsync(cancellationToken);

    public void Add(ReminderSetting setting) => db.ReminderSettings.Add(setting);

    public Task<PushSubscription?> FindSubscriptionAsync(string endpoint, CancellationToken cancellationToken) =>
        db.PushSubscriptions.SingleOrDefaultAsync(s => s.Endpoint == endpoint, cancellationToken);

    public async Task<IReadOnlyList<PushSubscription>> ListSubscriptionsAsync(CancellationToken cancellationToken) =>
        await db.PushSubscriptions.OrderBy(s => s.SavedAt).ToListAsync(cancellationToken);

    public void Add(PushSubscription subscription) => db.PushSubscriptions.Add(subscription);

    public void Remove(PushSubscription subscription) => db.PushSubscriptions.Remove(subscription);

    public async Task<IReadOnlySet<SentReminder>> ListSentAsync(DateTime since, CancellationToken cancellationToken) =>
        (await db.SentReminders.AsNoTracking().Where(s => s.PlannedAt >= since).ToListAsync(cancellationToken))
            .ToHashSet();

    public void Add(SentReminder sent) => db.SentReminders.Add(sent);

    public Task DeleteSentAsync(DateTime before, CancellationToken cancellationToken) =>
        db.SentReminders.Where(s => s.PlannedAt < before).ExecuteDeleteAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
