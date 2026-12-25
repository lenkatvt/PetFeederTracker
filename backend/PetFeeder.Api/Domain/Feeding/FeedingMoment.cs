namespace PetFeeder.Api.Domain.Feeding;

/// <summary>A planned feeding, in the local time of the group or the owner.</summary>
public class FeedingMoment
{
    public Guid Id { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Weekdays Days { get; private set; }
    public TimeOnly Time { get; private set; }
    public Portion Portion { get; private set; } = null!;
    public string? Notes { get; private set; }
    public Guid? AssignedUserId { get; private set; }

    private FeedingMoment() { }

    internal FeedingMoment(Guid scheduleId, FeedingMomentDetails details)
    {
        if (details.Days == Weekdays.None || (details.Days & ~Weekdays.EveryDay) != 0)
            throw new DomainRuleException("Choose at least one day of the week.");

        Id = Guid.CreateVersion7();
        ScheduleId = scheduleId;
        Days = details.Days;
        Time = details.Time;
        Portion = details.Portion;
        Notes = Guard.OptionalText(details.Notes, FeedingSchedule.NotesMaxLength, "The notes");
        AssignedUserId = details.AssignedUserId;
    }
}
