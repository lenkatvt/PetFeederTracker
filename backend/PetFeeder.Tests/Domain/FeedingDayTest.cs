using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Tests.Domain;

public class FeedingDayTest
{
    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");
    private static readonly FeedingRules Rules = new(90, 60, 60);
    private static readonly DateOnly Friday = new(2026, 12, 25);
    private static readonly DateTime Earlier = Utc(1, 0).AddDays(-30);
    private static readonly Guid Animal = Guid.NewGuid();

    private static DateTime Utc(int hour, int minute) => new(2026, 12, 25, hour, minute, 0, DateTimeKind.Utc);

    private static Portion Grams(decimal amount, string food = "Kibble") => new(food, amount, FoodUnit.Gram);

    private static FeedingMomentDetails At(
        int hour, Weekdays days = Weekdays.EveryDay, string food = "Kibble", decimal amount = 100) =>
        new(days, new TimeOnly(hour, 0), Grams(amount, food));

    private static FeedingSchedule Schedule(DateTime from, params FeedingMomentDetails[] moments) =>
        FeedingSchedule.Start(Animal, moments, from);

    private static FeedingRecord Meal(FeedingMoment? moment, decimal amount, DateTime fedAt, string food = "Kibble") =>
        FeedingRecord.Meal(
            Guid.NewGuid(), Animal, Guid.NewGuid(), Grams(amount, food), fedAt, fedAt,
            moment is null ? null : new PlannedFeeding(moment.Id, Friday));

    private static FeedingDay Day(DateTime now, FeedingSchedule schedule, params FeedingRecord[] meals) =>
        FeedingDay.Create(Friday, [schedule], meals, Brussels, Rules, now);

    // In Brussels 12:00 is 11:00 UTC in winter.
    [Theory]
    [InlineData(9, 59, FeedingStatus.Planned)]
    [InlineData(10, 0, FeedingStatus.Soon)]
    [InlineData(11, 0, FeedingStatus.Soon)]
    [InlineData(11, 1, FeedingStatus.Overdue)]
    public void UnfedMomentShouldFollowTheClock(int hour, int minute, FeedingStatus expected)
    {
        var day = Day(Utc(hour, minute), Schedule(Earlier, At(12)));

        var moment = Assert.Single(day.Moments);
        Assert.Equal((expected, 0m, Utc(11, 0)), (moment.Status, moment.Given, moment.PlannedAt));
        Assert.Equal((Friday, expected), (day.Date, day.Status));
    }

    [Fact]
    public void FoodAtTheSameTimeShouldHaveAFixedOrder()
    {
        var day = Day(Utc(9, 0), Schedule(Earlier, At(12, food: "tuna"), At(12), At(8, food: "Zucchini"), At(12, food: "Beef")));

        Assert.Equal(["Zucchini", "Beef", "Kibble", "tuna"], day.Moments.Select(m => m.Moment.Portion.FoodType));
    }

    [Theory]
    [InlineData(1, FeedingStatus.Partial)]
    [InlineData(89, FeedingStatus.Partial)]
    [InlineData(90, FeedingStatus.Completed)]
    [InlineData(120, FeedingStatus.Completed)]
    public void FedMomentShouldFollowTheAmount(int amount, FeedingStatus expected)
    {
        var schedule = Schedule(Earlier, At(12));

        var day = Day(Utc(15, 0), schedule, Meal(schedule.Moments.Single(), amount, Utc(11, 0)));

        Assert.Equal((expected, (decimal)amount), (day.Moments.Single().Status, day.Moments.Single().Given));
    }

    [Fact]
    public void SeveralMealsShouldAddUp()
    {
        var schedule = Schedule(Earlier, At(12));
        var moment = schedule.Moments.Single();
        var late = Meal(moment, 50, Utc(12, 0));
        var early = Meal(moment, 45, Utc(11, 0));

        var planned = Day(Utc(15, 0), schedule, late, early).Moments.Single();

        Assert.Equal((FeedingStatus.Completed, 95m), (planned.Status, planned.Given));
        Assert.Equal([early, late], planned.Meals);
    }

    [Fact]
    public void MealShouldCountForItsOwnMomentOnly()
    {
        var schedule = Schedule(Earlier, At(18), At(8));
        var morning = schedule.Moments.Single(m => m.Time.Hour == 8);

        var day = Day(Utc(8, 0), schedule, Meal(morning, 100, Utc(7, 0)), Meal(null, 100, Utc(7, 30)));

        Assert.Equal([8, 18], day.Moments.Select(m => m.Moment.Time.Hour));
        Assert.Equal([FeedingStatus.Completed, FeedingStatus.Planned], day.Moments.Select(m => m.Status));
    }

    [Fact]
    public void DayShouldOnlyHoldTheMomentsOfItsWeekday()
    {
        var day = Day(Utc(8, 0), Schedule(Earlier, At(12, Weekdays.Saturday)));

        Assert.Empty(day.Moments);
        Assert.Null(day.Status);
    }

    [Fact]
    public void DayShouldShowItsMostUrgentStatus()
    {
        // 08:00 completed, 10:00 partial, 12:00 overdue, 13:00 soon, 20:00 planned.
        var schedule = Schedule(Earlier, At(8), At(10), At(12), At(13), At(20));
        FeedingMoment Of(int hour) => schedule.Moments.Single(m => m.Time.Hour == hour);
        FeedingStatus? Status(params int[] completed) => Day(
            Utc(11, 30), schedule,
            completed.Select(h => Meal(Of(h), 100, Utc(9, 0))).Append(Meal(Of(10), 20, Utc(9, 0))).ToArray()).Status;

        Assert.Equal(FeedingStatus.Overdue, Status(8));
        Assert.Equal(FeedingStatus.Soon, Status(8, 12));
        Assert.Equal(FeedingStatus.Partial, Status(8, 12, 13));
        Assert.Equal(FeedingStatus.Planned, Status(8, 10, 12, 13));
        Assert.Equal(FeedingStatus.Completed, Status(8, 10, 12, 13, 20));
    }

    [Fact]
    public void ChangeInTheAfternoonShouldKeepTheMorning()
    {
        var old = Schedule(Earlier, At(8), At(18));
        old.End(Utc(13, 0));
        var current = Schedule(Utc(13, 0), At(9), At(19));

        var day = FeedingDay.Create(Friday, [current, old], [], Brussels, Rules, Utc(14, 0));

        Assert.Equal([8, 19], day.Moments.Select(m => m.Moment.Time.Hour));
    }

    [Theory]
    [InlineData(Weekdays.EveryDay, 26)]
    [InlineData(Weekdays.Monday, 28)]
    [InlineData(Weekdays.Friday, 32)] // the same day next week
    public void DayShouldKnowTheFirstTimeAfterIt(Weekdays days, int dayOfDecember)
    {
        var day = Day(Utc(8, 0), Schedule(Earlier, At(18, days), At(9, days)));

        Assert.Equal(new PlannedTime(new DateOnly(2026, 12, 1).AddDays(dayOfDecember - 1), new TimeOnly(9, 0)), day.Next);
    }

    [Fact]
    public void NextTimeShouldComeFromTheCurrentScheduleOnly()
    {
        var old = Schedule(Earlier, At(8));
        old.End(Utc(13, 0));

        Assert.Null(FeedingDay.Create(Friday, [old], [], Brussels, Rules, Utc(14, 0)).Next);
        var next = FeedingDay.Create(Friday, [old, Schedule(Utc(13, 0), At(10))], [], Brussels, Rules, Utc(14, 0)).Next;
        Assert.Equal(new TimeOnly(10, 0), next?.Time);
    }

    [Theory]
    [InlineData("Kibble", 18, 80, true)]
    [InlineData("Fish", 18, 80, false)]
    [InlineData("Kibble", 19, 80, false)]
    public void MealGivenEarlyShouldCountForTheMomentThatReplacesIt(string food, int hour, int amount, bool counts)
    {
        var old = Schedule(Earlier, At(18));
        old.End(Utc(16, 30));
        var current = Schedule(Utc(16, 30), At(hour, food: food, amount: amount));
        var meal = Meal(old.Moments.Single(), 100, Utc(16, 0));

        var day = FeedingDay.Create(Friday, [old, current], [meal], Brussels, Rules, Utc(16, 40));

        Assert.Equal(counts ? 100 : 0, day.Moments.Single().Given);
        Assert.Equal(counts ? day.Moments.Single() : null, day.For(old.Moments.Single()));
        Assert.Equal(day.Moments.Single(), day.For(current.Moments.Single()));
    }

    [Fact]
    public void MealOfAnUnknownMomentShouldNotCount()
    {
        var other = Schedule(Earlier, At(12));

        var day = Day(Utc(8, 0), Schedule(Earlier, At(12)), Meal(other.Moments.Single(), 100, Utc(8, 0)));

        Assert.Equal(0, day.Moments.Single().Given);
    }

    [Fact]
    public void ScheduleShouldApplyFromItsStartUntilItsEnd()
    {
        var schedule = Schedule(Utc(8, 0), At(12));
        Assert.Equal((false, true, true),
            (schedule.AppliesAt(Utc(7, 59)), schedule.AppliesAt(Utc(8, 0)), schedule.AppliesAt(Utc(20, 0))));

        schedule.End(Utc(12, 0));

        Assert.Equal((true, false), (schedule.AppliesAt(Utc(11, 59)), schedule.AppliesAt(Utc(12, 0))));
    }

    [Theory]
    [InlineData(3, 28, 1, 30)] // 02:30 does not exist that night and becomes 03:30 summer time
    [InlineData(3, 29, 0, 30)]
    [InlineData(1, 10, 1, 30)]
    public void PlannedTimeShouldFollowSummerTime(int month, int day, int utcHour, int utcMinute)
    {
        var moment = Schedule(Earlier, new FeedingMomentDetails(Weekdays.EveryDay, new TimeOnly(2, 30), Grams(1)))
            .Moments.Single();

        Assert.Equal(
            new DateTime(2027, month, day, utcHour, utcMinute, 0), moment.PlannedAt(new DateOnly(2027, month, day), Brussels));
    }

    [Fact]
    public void MomentShouldAcceptAMealUpToADayAway()
    {
        var moment = Schedule(Earlier, At(12, Weekdays.Friday)).Moments.Single();

        moment.RequireFits(Friday, Grams(1), Utc(11, 0).AddDays(-1), Brussels);
        moment.RequireFits(Friday, Grams(1), Utc(11, 0).AddDays(1), Brussels);

        void Refuse(string message, DateOnly date, Portion portion, DateTime fedAt) => Assert.Equal(
            message,
            Assert.Throws<DomainRuleException>(() => moment.RequireFits(date, portion, fedAt, Brussels)).Message);
        Refuse("The feeding is more than a day away from its planned time.", Friday, Grams(1), Utc(11, 1).AddDays(1));
        Refuse("This moment is not planned on that day.", Friday.AddDays(1), Grams(1), Utc(11, 0));
        Refuse("The unit differs from the schedule.", Friday, new Portion("Kibble", 1, FoodUnit.Piece), Utc(11, 0));
    }

    [Theory]
    [InlineData(59, true)]
    [InlineData(-59, true)]
    [InlineData(60, false)]
    [InlineData(-60, false)]
    public void MealsCloseTogetherShouldWarn(int minutes, bool warns)
    {
        var previous = Meal(null, 10, Utc(12, 0));

        var found = DoubleFeeding.Find(Meal(null, 10, Utc(12, 0).AddMinutes(minutes)), [previous], null, null, Rules);

        Assert.Equal(warns ? new DoubleFeeding(previous, false) : null, found);
    }

    [Fact]
    public void WarningShouldNameTheLatestMeal()
    {
        var latest = Meal(null, 10, Utc(12, 0));

        var found = DoubleFeeding.Find(
            Meal(null, 10, Utc(12, 10)), [Meal(null, 10, Utc(11, 50)), latest], null, null, Rules);

        Assert.Same(latest, found?.Previous);
    }

    [Fact]
    public void SnacksAndUndoneMealsShouldNotWarn()
    {
        var undone = Meal(null, 10, Utc(12, 0));
        undone.Undo(Utc(12, 1));
        var snack = FeedingRecord.Snack(Guid.NewGuid(), Animal, Guid.NewGuid(), Grams(5), Utc(12, 0), Utc(12, 0));

        Assert.Null(DoubleFeeding.Find(Meal(null, 10, Utc(12, 5)), [undone, snack], null, null, Rules));
    }

    [Fact]
    public void CompletedMomentShouldWarnEvenHoursLater()
    {
        var schedule = Schedule(Earlier, At(8));
        var moment = schedule.Moments.Single();
        var first = Meal(moment, 50, Utc(7, 0));
        var last = Meal(moment, 50, Utc(7, 10));

        DoubleFeeding? Find(params FeedingRecord[] earlier) => DoubleFeeding.Find(
            Meal(moment, 100, Utc(12, 0)), [], schedule, Day(Utc(12, 0), schedule, earlier).For(moment), Rules);

        Assert.Equal(new DoubleFeeding(last, true), Find(first, last));
        Assert.Null(Find(first));
    }

    [Fact]
    public void TwoFoodsAtTheSameTimeShouldNotWarn()
    {
        var schedule = Schedule(Earlier, At(8), At(8, food: "Fish"), At(9));
        var (kibble, fish, later) = (schedule.Moments.ElementAt(0), schedule.Moments.ElementAt(1), schedule.Moments.ElementAt(2));
        var given = Meal(kibble, 100, Utc(7, 0));

        Assert.Null(DoubleFeeding.Find(Meal(fish, 100, Utc(7, 1), "Fish"), [given], schedule, null, Rules));
        Assert.NotNull(DoubleFeeding.Find(Meal(later, 100, Utc(7, 1)), [given], schedule, null, Rules));
        Assert.NotNull(DoubleFeeding.Find(Meal(kibble, 100, Utc(7, 1)), [given], schedule, null, Rules));
    }

    [Fact]
    public void RulesShouldHoldTheirLimits()
    {
        var rules = new FeedingRules(100, 0, 0);

        Assert.Equal((1m, TimeSpan.Zero, TimeSpan.Zero), (rules.CompletedShare, rules.Soon, rules.Repeat));
        Assert.Equal(0.01m, new FeedingRules(1, 1, 2).CompletedShare);
    }

    [Theory]
    [InlineData(0, 1, 1, "The completed percentage must be from 1 to 100.")]
    [InlineData(101, 1, 1, "The completed percentage must be from 1 to 100.")]
    [InlineData(90, -1, 1, "The minutes cannot be negative.")]
    [InlineData(90, 1, -1, "The minutes cannot be negative.")]
    public void RulesShouldRefuseImpossibleLimits(int percent, int soon, int repeat, string message) =>
        Assert.Equal(message, Assert.Throws<DomainRuleException>(() => new FeedingRules(percent, soon, repeat)).Message);
}
