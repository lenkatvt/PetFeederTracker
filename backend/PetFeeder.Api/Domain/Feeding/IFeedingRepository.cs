namespace PetFeeder.Api.Domain.Feeding;

public interface IFeedingRepository
{
    /// <summary>Also finds a feeding that was undone.</summary>
    Task<FeedingRecord?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The newest first, without those that were undone.</summary>
    Task<IReadOnlyList<FeedingRecord>> ListAsync(
        Guid animalId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>The newest of all these animals, without those that were undone.</summary>
    Task<IReadOnlyList<FeedingRecord>> ListNewestAsync(
        IReadOnlyCollection<Guid> animalIds, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedingRecord>> ListBetweenAsync(
        Guid animalId, DateTime from, DateTime until, CancellationToken cancellationToken);

    /// <summary>The meals that count for a planned moment on this date.</summary>
    Task<IReadOnlyList<FeedingRecord>> ListPlannedForAsync(
        IReadOnlyCollection<Guid> animalIds, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Of the user's own animals, and what the user gave or registered for others. The oldest first, also what was undone.
    /// </summary>
    Task<IReadOnlyList<FeedingRecord>> ListOfUserAsync(Guid userId, CancellationToken cancellationToken);

    void Add(FeedingRecord feeding);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Lets nobody else write until the work is done, so two people cannot pass the same check at once.</summary>
    Task<T> ExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);
}
