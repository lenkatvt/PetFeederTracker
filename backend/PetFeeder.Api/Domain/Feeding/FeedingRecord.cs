namespace PetFeeder.Api.Domain.Feeding;

public enum FeedingKind { Meal, Snack }

/// <summary>The planned moment a meal counts for.</summary>
public record PlannedFeeding(Guid MomentId, DateOnly Date);

/// <summary>Food that an animal really got.</summary>
public class FeedingRecord
{
    /// <summary>Chosen by the app, so sending the same offline record twice stores it once.</summary>
    public Guid Id { get; private set; }

    public Guid AnimalId { get; private set; }
    public FeedingKind Kind { get; private set; }
    public Guid? FeedingMomentId { get; private set; }
    public DateOnly? PlannedDate { get; private set; }

    /// <summary>Null after that person deleted their account.</summary>
    public Guid? FedByUserId { get; private set; }

    /// <summary>Usually the same person. Null after that person deleted their account.</summary>
    public Guid? RegisteredByUserId { get; private set; }

    public DateTime FedAt { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public Portion Portion { get; private set; } = null!;
    public string? Notes { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private FeedingRecord() { }

    public static FeedingRecord Meal(
        Guid id, Guid animalId, Guid fedByUserId, Portion portion, DateTime fedAt, DateTime now,
        PlannedFeeding? planned = null, string? notes = null, Guid? registeredByUserId = null)
    {
        var record = Create(
            id, animalId, fedByUserId, FeedingKind.Meal, portion, fedAt, now, notes, registeredByUserId);
        record.FeedingMomentId = planned?.MomentId;
        record.PlannedDate = planned?.Date;
        return record;
    }

    /// <summary>A snack never counts for the schedule.</summary>
    public static FeedingRecord Snack(
        Guid id, Guid animalId, Guid fedByUserId, Portion portion, DateTime fedAt, DateTime now,
        string? notes = null, Guid? registeredByUserId = null) =>
        Create(id, animalId, fedByUserId, FeedingKind.Snack, portion, fedAt, now, notes, registeredByUserId);

    public void Undo(DateTime now) => DeletedAt ??= now;

    private static FeedingRecord Create(
        Guid id, Guid animalId, Guid fedByUserId, FeedingKind kind, Portion portion, DateTime fedAt, DateTime now,
        string? notes, Guid? registeredByUserId)
    {
        if (id == Guid.Empty) throw new DomainRuleException("The feeding needs an id.");

        // Clocks of phones differ a little.
        if (fedAt > now.AddMinutes(5)) throw new DomainRuleException("The feeding time cannot be in the future.");
        if (fedAt < now.AddYears(-1)) throw new DomainRuleException("The feeding time is more than a year ago.");

        return new FeedingRecord
        {
            Id = id,
            AnimalId = animalId,
            FedByUserId = fedByUserId,
            RegisteredByUserId = registeredByUserId ?? fedByUserId,
            Kind = kind,
            Portion = portion,
            FedAt = fedAt,
            RegisteredAt = now,
            Notes = Guard.OptionalText(notes, FeedingSchedule.NotesMaxLength, "The notes")
        };
    }
}
