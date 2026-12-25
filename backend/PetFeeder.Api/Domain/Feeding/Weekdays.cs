namespace PetFeeder.Api.Domain.Feeding;

[Flags]
public enum Weekdays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
    EveryDay = 127
}

public static class WeekdaysExtensions
{
    public static bool Includes(this Weekdays days, DateOnly date)
    {
        // DayOfWeek starts at Sunday = 0, Weekdays at Monday = 1.
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return days.HasFlag((Weekdays)(1 << daysSinceMonday));
    }
}
