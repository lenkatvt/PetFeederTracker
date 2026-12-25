namespace PetFeeder.Api.Domain.Feeding;

public enum FeedingStatus { Planned, Soon, Overdue, Partial, Completed }

/// <summary>One planned moment on one day, with the meals that count for it.</summary>
public record DayMoment(
    FeedingMoment Moment, DateTime PlannedAt, IReadOnlyList<FeedingRecord> Meals, FeedingStatus Status)
{
    public decimal Given => Meals.Sum(m => m.Portion.Amount);
}

/// <summary>What one animal should get and already got on one day.</summary>
/// <param name="Next">The first planned time after this day, or null without a current schedule.</param>
public record FeedingDay(DateOnly Date, IReadOnlyList<DayMoment> Moments, PlannedTime? Next)
{
    // What needs attention first comes first.
    private static readonly FeedingStatus[] ByUrgency =
        [FeedingStatus.Overdue, FeedingStatus.Soon, FeedingStatus.Partial, FeedingStatus.Planned, FeedingStatus.Completed];

    /// <summary>The most urgent status of its moments, or null when nothing is planned.</summary>
    public FeedingStatus? Status =>
        Moments.Count == 0 ? null : Moments.Select(m => m.Status).MinBy(s => Array.IndexOf(ByUrgency, s));

    /// <param name="versions">Every version of the schedule that applied at some time of the day.</param>
    /// <param name="meals">The meals that count for this date.</param>
    public static FeedingDay Create(
        DateOnly date, IReadOnlyCollection<FeedingSchedule> versions, IReadOnlyCollection<FeedingRecord> meals,
        TimeZoneInfo timeZone, FeedingRules rules, DateTime now)
    {
        // A moment belongs to the version that applied at its time, so a change in the afternoon keeps the morning.
        var planned = versions
            .SelectMany(v => v.Moments
                .Where(m => m.Days.Includes(date) && v.AppliesAt(m.PlannedAt(date, timeZone))))
            // A fixed order for two kinds of food at the same time.
            .OrderBy(m => m.Time).ThenBy(m => m.Portion.FoodType, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var known = versions.SelectMany(v => v.Moments).ToDictionary(m => m.Id);

        var mealsByMoment = meals
            .Where(m => m.FeedingMomentId is { } id && known.ContainsKey(id))
            .ToLookup(m => Find(planned, known[m.FeedingMomentId!.Value])?.Id);

        var moments = planned
            .Select(m =>
            {
                var plannedAt = m.PlannedAt(date, timeZone);
                var given = mealsByMoment[m.Id].OrderBy(meal => meal.FedAt).ToList();
                return new DayMoment(m, plannedAt, given, StatusOf(m, plannedAt, given, rules, now));
            })
            .ToList();
        return new FeedingDay(date, moments, versions.SingleOrDefault(v => v.ValidUntil is null)?.NextAfter(date));
    }

    public DayMoment? For(FeedingMoment moment)
    {
        var found = Find(Moments.Select(m => m.Moment).ToList(), moment);
        return found is null ? null : Moments.Single(m => m.Moment == found);
    }

    /// <summary>
    /// The moment itself, or the one that took its place in a newer version.
    /// Otherwise an animal fed a little early would seem hungry again after a change of the schedule.
    /// </summary>
    private static FeedingMoment? Find(IReadOnlyCollection<FeedingMoment> planned, FeedingMoment moment) =>
        planned.FirstOrDefault(m => m.Id == moment.Id)
        ?? planned.FirstOrDefault(m => m.Time == moment.Time
            && m.Portion.FoodType == moment.Portion.FoodType && m.Portion.Unit == moment.Portion.Unit);

    private static FeedingStatus StatusOf(
        FeedingMoment moment, DateTime plannedAt, IReadOnlyCollection<FeedingRecord> meals, FeedingRules rules,
        DateTime now)
    {
        var given = meals.Sum(m => m.Portion.Amount);
        if (given >= moment.Portion.Amount * rules.CompletedShare) return FeedingStatus.Completed;
        if (given > 0) return FeedingStatus.Partial;
        if (plannedAt < now) return FeedingStatus.Overdue;
        return plannedAt - now <= rules.Soon ? FeedingStatus.Soon : FeedingStatus.Planned;
    }
}
