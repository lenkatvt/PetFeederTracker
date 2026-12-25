namespace PetFeeder.Api.Domain.Feeding;

/// <summary>What the user fills in for one feeding moment.</summary>
public record FeedingMomentDetails(
    Weekdays Days,
    TimeOnly Time,
    Portion Portion,
    string? Notes = null,
    Guid? AssignedUserId = null);

/// <summary>A planned time, in the local time of the group or the owner.</summary>
public record PlannedTime(DateOnly Date, TimeOnly Time);

/// <summary>
/// One version of an animal's schedule. A change ends this version and starts a new one,
/// so the history of earlier days keeps the schedule that applied then.
/// </summary>
public class FeedingSchedule
{
    public const int NotesMaxLength = 500;
    public const int MaxMoments = 24;

    private readonly List<FeedingMoment> _moments = [];

    public Guid Id { get; private set; }
    public Guid AnimalId { get; private set; }
    public DateTime ValidFrom { get; private set; }

    /// <summary>The first instant this version no longer applies, or null while it is current.</summary>
    public DateTime? ValidUntil { get; private set; }

    public IReadOnlyCollection<FeedingMoment> Moments => _moments.AsReadOnly();

    private FeedingSchedule(Guid animalId, DateTime validFrom)
    {
        AnimalId = animalId;
        ValidFrom = validFrom;
    }

    public static FeedingSchedule Start(
        Guid animalId, IReadOnlyCollection<FeedingMomentDetails> moments, DateTime validFrom)
    {
        if (moments.Count is 0 or > MaxMoments)
            throw new DomainRuleException($"A schedule has 1 to {MaxMoments} feeding moments.");

        var schedule = new FeedingSchedule(animalId, validFrom) { Id = Guid.CreateVersion7() };
        schedule._moments.AddRange(moments.Select(m => new FeedingMoment(schedule.Id, m)));
        return schedule;
    }

    public bool AppliesAt(DateTime at) => ValidFrom <= at && (ValidUntil is null || at < ValidUntil);

    /// <summary>The first planned time on a later date.</summary>
    public PlannedTime NextAfter(DateOnly date) =>
        Enumerable.Range(1, 7)
            .Select(date.AddDays)
            .SelectMany(day => _moments.Where(m => m.Days.Includes(day)).Select(m => new PlannedTime(day, m.Time)))
            .MinBy(planned => planned.Date.ToDateTime(planned.Time))!;

    public void End(DateTime at)
    {
        if (ValidUntil is not null) throw new DomainRuleException("This schedule has already ended.");
        if (at < ValidFrom) throw new DomainRuleException("A schedule cannot end before it starts.");
        ValidUntil = at;
    }
}
