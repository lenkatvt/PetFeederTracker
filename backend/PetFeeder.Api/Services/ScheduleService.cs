using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Services;

public class ScheduleService(AnimalService animals, IScheduleRepository schedules)
{
    /// <summary>The current schedules of all animals the caller can see.</summary>
    public async Task<IReadOnlyList<FeedingSchedule>> ListAsync(
        CallerIdentity caller, CancellationToken cancellationToken)
    {
        var visible = await animals.ListAsync(caller, cancellationToken);
        return await schedules.ListCurrentAsync(visible.Select(v => v.Animal.Id).ToList(), cancellationToken);
    }

    public async Task<FeedingSchedule?> GetAsync(
        CallerIdentity caller, Guid animalId, CancellationToken cancellationToken)
    {
        await animals.GetAsync(caller, animalId, cancellationToken);
        return await schedules.FindCurrentAsync(animalId, cancellationToken);
    }

    /// <summary>Starts a new version of the schedule. Without moments the animal no longer has one.</summary>
    public async Task<FeedingSchedule?> ReplaceAsync(
        CallerIdentity caller, Guid animalId, IReadOnlyCollection<FeedingMomentDetails> moments,
        CancellationToken cancellationToken)
    {
        var visible = await animals.GetAsync(caller, animalId, cancellationToken);
        visible.RequireEdit();
        return await schedules.ReplaceCurrentAsync(
            animalId,
            now => moments.Count == 0 ? null : FeedingSchedule.Start(animalId, moments, now),
            cancellationToken);
    }
}
