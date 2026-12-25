using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class FeedingRepository(PetFeederDbContext db) : IFeedingRepository
{
    public Task<FeedingRecord?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.FeedingRecords.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<FeedingRecord>> ListAsync(
        Guid animalId, int skip, int take, CancellationToken cancellationToken) =>
        await Present().Where(r => r.AnimalId == animalId)
            .OrderByDescending(r => r.FedAt).ThenByDescending(r => r.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedingRecord>> ListNewestAsync(
        IReadOnlyCollection<Guid> animalIds, int take, CancellationToken cancellationToken) =>
        await Present().Where(r => animalIds.Contains(r.AnimalId))
            .OrderByDescending(r => r.FedAt).ThenByDescending(r => r.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedingRecord>> ListBetweenAsync(
        Guid animalId, DateTime from, DateTime until, CancellationToken cancellationToken) =>
        await Present().Where(r => r.AnimalId == animalId && r.FedAt >= from && r.FedAt <= until)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedingRecord>> ListPlannedForAsync(
        IReadOnlyCollection<Guid> animalIds, DateOnly date, CancellationToken cancellationToken) =>
        await Present().Where(r => animalIds.Contains(r.AnimalId) && r.PlannedDate == date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedingRecord>> ListOfUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.FeedingRecords
            .Where(r => r.FedByUserId == userId || r.RegisteredByUserId == userId
                || db.Animals.Any(a => a.Id == r.AnimalId && a.OwnerId == userId))
            .OrderBy(r => r.FedAt)
            .ToListAsync(cancellationToken);

    public void Add(FeedingRecord feeding) => db.FeedingRecords.Add(feeding);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task<T> ExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken) =>
        db.ExclusivelyAsync(work, cancellationToken);

    private IQueryable<FeedingRecord> Present() => db.FeedingRecords.Where(r => r.DeletedAt == null);
}
