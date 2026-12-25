using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class ScheduleRepository(PetFeederDbContext db, TimeProvider time) : IScheduleRepository
{
    public Task<FeedingSchedule?> FindCurrentAsync(Guid animalId, CancellationToken cancellationToken) =>
        Current().SingleOrDefaultAsync(s => s.AnimalId == animalId, cancellationToken);

    public async Task<IReadOnlyList<FeedingSchedule>> ListCurrentAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken) =>
        await Current().Where(s => animalIds.Contains(s.AnimalId)).ToListAsync(cancellationToken);

    public async Task<FeedingSchedule?> ReplaceCurrentAsync(
        Guid animalId, Func<DateTime, FeedingSchedule?> createNext, CancellationToken cancellationToken)
    {
        // SQLite lets one writing transaction in at a time, so the current version is really the current one.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = time.GetUtcNow().UtcDateTime;
        var next = createNext(now);
        var current = await FindCurrentAsync(animalId, cancellationToken);

        // Saved before the next one is added, because an animal has at most one current schedule.
        current?.End(now);
        await db.SaveChangesAsync(cancellationToken);
        if (next is not null) db.FeedingSchedules.Add(next);
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return next;
    }

    private IQueryable<FeedingSchedule> Current() =>
        db.FeedingSchedules.Include(s => s.Moments).Where(s => s.ValidUntil == null);
}
