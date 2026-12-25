using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Services;

/// <summary>Collects what is needed to work out the day of an animal.</summary>
public class FeedingDayReader(
    IAnimalRepository animals, IScheduleRepository schedules, IFeedingRepository feedings, FeedingRules rules,
    TimeProvider time)
{
    /// <param name="date">Today when it is null, which can differ between time zones.</param>
    public async Task<IReadOnlyDictionary<Guid, FeedingDay>> ListAsync(
        IReadOnlyCollection<Guid> animalIds, DateOnly? date, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var timeZones = await animals.ListTimeZonesAsync(animalIds, cancellationToken);
        var days = new Dictionary<Guid, FeedingDay>();

        foreach (var group in timeZones.GroupBy(z => z.Value, z => z.Key))
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(group.Key);
            var day = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, timeZone));
            var ids = group.ToList();

            // A day is at most two days wide around its date, whatever the time zone. The day itself picks what applies.
            var start = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var versions = (await schedules.ListBetweenAsync(
                ids, start.AddDays(-1), start.AddDays(2), cancellationToken)).ToLookup(s => s.AnimalId);
            var meals = (await feedings.ListPlannedForAsync(ids, day, cancellationToken)).ToLookup(m => m.AnimalId);

            foreach (var id in ids)
            {
                days[id] = FeedingDay.Create(day, versions[id].ToList(), meals[id].ToList(), timeZone, rules, now);
            }
        }

        return days;
    }
}
