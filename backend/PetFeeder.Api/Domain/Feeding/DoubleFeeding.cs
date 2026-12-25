namespace PetFeeder.Api.Domain.Feeding;

/// <summary>The animal probably got this meal already.</summary>
/// <param name="Previous">The meal it got before.</param>
/// <param name="MomentCompleted">True when the planned moment is completed, false when it only ate very recently.</param>
public record DoubleFeeding(FeedingRecord Previous, bool MomentCompleted)
{
    /// <param name="recent">Other meals of the same animal.</param>
    /// <param name="schedule">The version that holds the moment of the meal, if it counts for one.</param>
    /// <param name="planned">The moment the meal counts for on its day.</param>
    public static DoubleFeeding? Find(
        FeedingRecord meal, IEnumerable<FeedingRecord> recent, FeedingSchedule? schedule, DayMoment? planned,
        FeedingRules rules)
    {
        if (planned is { Status: FeedingStatus.Completed }) return new DoubleFeeding(planned.Meals[^1], true);

        // Two kinds of food at the same time are two moments, and no reason for a warning.
        var time = schedule?.Moments.Single(m => m.Id == meal.FeedingMomentId).Time;
        var together = (schedule?.Moments ?? [])
            .Where(m => m.Time == time && m.Id != meal.FeedingMomentId)
            .Select(m => (Guid?)m.Id)
            .ToHashSet();

        var previous = recent
            .Where(r => r.Kind == FeedingKind.Meal && r.DeletedAt is null && !together.Contains(r.FeedingMomentId))
            .Where(r => (r.FedAt - meal.FedAt).Duration() < rules.Repeat)
            .MaxBy(r => r.FedAt);
        return previous is null ? null : new DoubleFeeding(previous, false);
    }
}
