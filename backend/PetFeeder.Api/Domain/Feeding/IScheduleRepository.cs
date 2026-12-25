namespace PetFeeder.Api.Domain.Feeding;

public interface IScheduleRepository
{
    Task<FeedingSchedule?> FindCurrentAsync(Guid animalId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedingSchedule>> ListCurrentAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken);

    /// <summary>All versions that applied at some time in this period.</summary>
    Task<IReadOnlyList<FeedingSchedule>> ListBetweenAsync(
        IReadOnlyCollection<Guid> animalIds, DateTime from, DateTime until, CancellationToken cancellationToken);

    /// <summary>The version that holds this moment, also when it has ended.</summary>
    Task<FeedingSchedule?> FindByMomentAsync(Guid animalId, Guid momentId, CancellationToken cancellationToken);

    /// <summary>
    /// Ends the current version and starts the next one, or none, as one step.
    /// When two people save at the same time, the second one follows the first.
    /// </summary>
    /// <param name="createNext">Gets called with the moment on which the change happens.</param>
    Task<FeedingSchedule?> ReplaceCurrentAsync(
        Guid animalId, Func<DateTime, FeedingSchedule?> createNext, CancellationToken cancellationToken);
}
