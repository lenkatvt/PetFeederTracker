using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Api.Domain.Reminders;

public enum ReminderKind { Upcoming, Overdue }

/// <summary>When one user wants to be reminded about one animal. Without one, the defaults apply.</summary>
public class ReminderSetting
{
    public const int DefaultMinutesBefore = 15;
    public const int DefaultOverdueAfterMinutes = 30;

    /// <summary>A reminder that is later than this helps nobody, for example after the server was down.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    public Guid UserId { get; private set; }
    public Guid AnimalId { get; private set; }

    /// <summary>Null when the user wants no reminder in advance.</summary>
    public int? MinutesBefore { get; private set; } = DefaultMinutesBefore;

    /// <summary>Null when the user wants no message about a missed feeding.</summary>
    public int? OverdueAfterMinutes { get; private set; } = DefaultOverdueAfterMinutes;

    public ReminderSetting(Guid userId, Guid animalId)
    {
        UserId = userId;
        AnimalId = animalId;
    }

    public void Change(int? minutesBefore, int? overdueAfterMinutes)
    {
        if (minutesBefore is < 0 or > 120)
            throw new DomainRuleException("A reminder comes at most 120 minutes in advance.");
        if (overdueAfterMinutes is < 5 or > 240)
            throw new DomainRuleException("A message about a missed feeding comes after 5 to 240 minutes.");
        (MinutesBefore, OverdueAfterMinutes) = (minutesBefore, overdueAfterMinutes);
    }

    /// <summary>The reminder to send now for this moment, or null.</summary>
    /// <param name="assignedTo">Whose turn it is. In advance only that person hears it, afterwards everyone.</param>
    public ReminderKind? DueAt(DayMoment moment, Guid? assignedTo, DateTime now)
    {
        if (moment.Status == FeedingStatus.Completed) return null;
        if (OverdueAfterMinutes is { } after && IsNow(moment.PlannedAt.AddMinutes(after))) return ReminderKind.Overdue;
        if (MinutesBefore is { } before && IsNow(moment.PlannedAt.AddMinutes(-before))
            && (assignedTo is null || assignedTo == UserId)) return ReminderKind.Upcoming;
        return null;

        bool IsNow(DateTime due) => due <= now && now < due + Window;
    }
}
