namespace PetFeeder.Api.Domain.Reminders;

/// <summary>Remembers what was sent, so nobody gets the same reminder twice, also after a restart.</summary>
public record SentReminder(Guid UserId, Guid AnimalId, DateTime PlannedAt, ReminderKind Kind);
