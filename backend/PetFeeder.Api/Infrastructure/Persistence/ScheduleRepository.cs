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

    public async Task<IReadOnlyList<FeedingSchedule>> ListBetweenAsync(
        IReadOnlyCollection<Guid> animalIds, DateTime from, DateTime until, CancellationToken cancellationToken) =>
        await Versions()
            .Where(s => animalIds.Contains(s.AnimalId) && s.ValidFrom < until
                && (s.ValidUntil == null || s.ValidUntil > from))
            .ToListAsync(cancellationToken);

    public Task<FeedingSchedule?> FindByMomentAsync(
        Guid animalId, Guid momentId, CancellationToken cancellationToken) =>
        Versions().SingleOrDefaultAsync(
            s => s.AnimalId == animalId && s.Moments.Any(m => m.Id == momentId), cancellationToken);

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

    private IQueryable<FeedingSchedule> Versions() => db.FeedingSchedules.Include(s => s.Moments);

    private IQueryable<FeedingSchedule> Current() => Versions().Where(s => s.ValidUntil == null);
}
