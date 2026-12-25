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
    private static readonly DayOfWeek[] FromMonday =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday,
        DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static bool Includes(this Weekdays days, DateOnly date) => days.HasFlag(ToWeekdays(date.DayOfWeek));

    public static Weekdays ToWeekdays(this IEnumerable<DayOfWeek> days) =>
        days.Aggregate(Weekdays.None, (all, day) => all | ToWeekdays(day));

    /// <summary>The separate days, from Monday to Sunday.</summary>
    public static IReadOnlyList<DayOfWeek> ToDays(this Weekdays days) =>
        FromMonday.Where(day => days.HasFlag(ToWeekdays(day))).ToList();

    private static Weekdays ToWeekdays(DayOfWeek day) => (Weekdays)(1 << Array.IndexOf(FromMonday, day));
}
