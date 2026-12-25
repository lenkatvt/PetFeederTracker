using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Services;

/// <param name="Schedule">Null when the animal has none.</param>
/// <param name="People">Who looks after the animal now. Someone else no longer counts as assigned.</param>
public record SeenSchedule(Guid AnimalId, FeedingSchedule? Schedule, IReadOnlyDictionary<Guid, string> People);

public class ScheduleService(
    AnimalService animals, IAnimalRepository animalRepository, IScheduleRepository schedules)
{
    /// <summary>The current schedules of all animals the caller can see.</summary>
    public async Task<IReadOnlyList<SeenSchedule>> ListAsync(
        CallerIdentity caller, CancellationToken cancellationToken)
    {
        var visible = await animals.ListAsync(caller, cancellationToken);
        var ids = visible.Select(v => v.Animal.Id).ToList();
        var people = await animalRepository.ListPeopleAsync(ids, cancellationToken);
        return (await schedules.ListCurrentAsync(ids, cancellationToken))
            .Select(s => new SeenSchedule(s.AnimalId, s, people[s.AnimalId]))
            .ToList();
    }

    public async Task<SeenSchedule> GetAsync(
        CallerIdentity caller, Guid animalId, CancellationToken cancellationToken)
    {
        await animals.GetAsync(caller, animalId, cancellationToken);
        return new SeenSchedule(
            animalId,
            await schedules.FindCurrentAsync(animalId, cancellationToken),
            await PeopleOfAsync(animalId, cancellationToken));
    }

    /// <summary>Starts a new version of the schedule. Without moments the animal no longer has one.</summary>
    public async Task<SeenSchedule> ReplaceAsync(
        CallerIdentity caller, Guid animalId, IReadOnlyCollection<FeedingMomentDetails> moments,
        CancellationToken cancellationToken)
    {
        var visible = await animals.GetAsync(caller, animalId, cancellationToken);
        visible.RequireEdit();
        var people = await PeopleOfAsync(animalId, cancellationToken);
        if (moments.Any(m => m.AssignedUserId is { } id && !people.ContainsKey(id)))
            throw new DomainRuleException("The assigned person does not look after this animal.");

        var schedule = await schedules.ReplaceCurrentAsync(
            animalId,
            now => moments.Count == 0 ? null : FeedingSchedule.Start(animalId, moments, now),
            cancellationToken);
        return new SeenSchedule(animalId, schedule, people);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> PeopleOfAsync(
        Guid animalId, CancellationToken cancellationToken) =>
        (await animalRepository.ListPeopleAsync([animalId], cancellationToken))[animalId];
}
