using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Feeding;

namespace PetFeeder.Tests.Domain;

public class FeedingTest
{
    private static readonly DateTime Now = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Portion Kibble = new("Kibble", 60, FoodUnit.Gram);
    private static readonly FeedingMomentDetails Morning = new(Weekdays.EveryDay, new TimeOnly(8, 0), Kibble);

    private readonly Guid _animal = Guid.NewGuid();
    private readonly Guid _user = Guid.NewGuid();

    [Fact]
    public void PortionShouldAcceptTheLargestAmount()
    {
        var portion = new Portion(" Hay ", 100_000, FoodUnit.Gram);

        Assert.Equal(("Hay", 100_000m, FoodUnit.Gram), (portion.FoodType, portion.Amount, portion.Unit));
    }

    [Theory]
    [InlineData("Hay", 0, FoodUnit.Gram, "The amount must be more than 0 and at most 100000.")]
    [InlineData("Hay", 100_001, FoodUnit.Gram, "The amount must be more than 0 and at most 100000.")]
    [InlineData("Hay", 1, (FoodUnit)9, "The unit is unknown.")]
    [InlineData("", 1, FoodUnit.Gram, "The food is required.")]
    public void PortionShouldRefuseInvalidValues(string food, int amount, FoodUnit unit, string message)
    {
        var error = Assert.Throws<DomainRuleException>(() => new Portion(food, amount, unit));

        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData(Weekdays.Monday, 21, true)]
    [InlineData(Weekdays.Friday, 25, true)]
    [InlineData(Weekdays.Sunday, 27, true)]
    [InlineData(Weekdays.Sunday, 21, false)]
    [InlineData(Weekdays.Saturday | Weekdays.Sunday, 26, true)]
    [InlineData(Weekdays.EveryDay, 23, true)]
    [InlineData(Weekdays.None, 23, false)]
    public void WeekdaysShouldKnowTheirDates(Weekdays days, int dayOfDecember2026, bool expected) =>
        Assert.Equal(expected, days.Includes(new DateOnly(2026, 12, dayOfDecember2026)));

    [Fact]
    public void WeekdaysShouldConvertToSeparateDaysFromMonday()
    {
        var days = new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Monday }.ToWeekdays();

        Assert.Equal(Weekdays.Monday | Weekdays.Sunday, days);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Sunday], days.ToDays());
        Assert.Equal(Weekdays.EveryDay, Weekdays.EveryDay.ToDays().ToWeekdays());
    }

    [Fact]
    public void ScheduleShouldHoldItsMoments()
    {
        var details = Morning with { Notes = " Warm water ", AssignedUserId = _user };

        var schedule = FeedingSchedule.Start(_animal, [details], Now);

        Assert.NotEqual(Guid.Empty, schedule.Id);
        Assert.Equal((_animal, Now, null), (schedule.AnimalId, schedule.ValidFrom, schedule.ValidUntil));
        var moment = Assert.Single(schedule.Moments);
        Assert.NotEqual(Guid.Empty, moment.Id);
        Assert.Equal((schedule.Id, Weekdays.EveryDay, new TimeOnly(8, 0)), (moment.ScheduleId, moment.Days, moment.Time));
        Assert.Equal((Kibble, "Warm water", _user), (moment.Portion, moment.Notes, moment.AssignedUserId));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    public void ScheduleShouldAcceptUpTo24Moments(int count) =>
        Assert.Equal(count, FeedingSchedule.Start(_animal, Enumerable.Repeat(Morning, count).ToList(), Now).Moments.Count);

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void ScheduleShouldRefuseTooFewOrTooManyMoments(int count)
    {
        var error = Assert.Throws<DomainRuleException>(
            () => FeedingSchedule.Start(_animal, Enumerable.Repeat(Morning, count).ToList(), Now));

        Assert.Equal("A schedule has 1 to 24 feeding moments.", error.Message);
    }

    [Theory]
    [InlineData(Weekdays.None)]
    [InlineData((Weekdays)128)]
    [InlineData((Weekdays)129)]
    public void MomentShouldNeedARealDay(Weekdays days)
    {
        var error = Assert.Throws<DomainRuleException>(
            () => FeedingSchedule.Start(_animal, [Morning with { Days = days }], Now));

        Assert.Equal("Choose at least one day of the week.", error.Message);
    }

    [Fact]
    public void ScheduleShouldEndOnce()
    {
        var schedule = FeedingSchedule.Start(_animal, [Morning], Now);

        schedule.End(Now);

        Assert.Equal(Now, schedule.ValidUntil);
        var error = Assert.Throws<DomainRuleException>(() => schedule.End(Now.AddDays(1)));
        Assert.Equal("This schedule has already ended.", error.Message);
        Assert.Equal(Now, schedule.ValidUntil);
    }

    [Fact]
    public void ScheduleShouldNotEndBeforeItStarts()
    {
        var schedule = FeedingSchedule.Start(_animal, [Morning], Now);

        var error = Assert.Throws<DomainRuleException>(() => schedule.End(Now.AddSeconds(-1)));

        Assert.Equal("A schedule cannot end before it starts.", error.Message);
        Assert.Null(schedule.ValidUntil);
    }

    [Fact]
    public void MealShouldCountForItsPlannedMoment()
    {
        var id = Guid.NewGuid();
        var planned = new PlannedFeeding(Guid.NewGuid(), new DateOnly(2026, 12, 25));

        var record = FeedingRecord.Meal(id, _animal, _user, Kibble, Now.AddHours(-1), Now, planned, " Ate slowly ");

        Assert.Equal((id, _animal, _user, FeedingKind.Meal), (record.Id, record.AnimalId, record.FedByUserId, record.Kind));
        Assert.Equal((Kibble, Now.AddHours(-1), Now), (record.Portion, record.FedAt, record.RegisteredAt));
        Assert.Equal((planned.MomentId, planned.Date), (record.FeedingMomentId, record.PlannedDate));
        Assert.Equal("Ate slowly", record.Notes);
        Assert.Null(record.DeletedAt);
    }

    [Fact]
    public void SnackShouldNotCountForAMoment()
    {
        var record = FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, Now, Now);

        Assert.Equal(FeedingKind.Snack, record.Kind);
        Assert.Null(record.FeedingMomentId);
        Assert.Null(record.PlannedDate);
    }

    [Fact]
    public void RecordShouldNeedAnId()
    {
        var error = Assert.Throws<DomainRuleException>(
            () => FeedingRecord.Snack(Guid.Empty, _animal, _user, Kibble, Now, Now));

        Assert.Equal("The feeding needs an id.", error.Message);
    }

    [Fact]
    public void RecordShouldAllowASmallClockDifferenceOnly()
    {
        var limit = Now.AddMinutes(5);

        Assert.Equal(limit, FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, limit, Now).FedAt);
        var error = Assert.Throws<DomainRuleException>(
            () => FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, limit.AddSeconds(1), Now));
        Assert.Equal("The feeding time cannot be in the future.", error.Message);
    }

    [Fact]
    public void RecordShouldNotBeOlderThanAYear()
    {
        var limit = Now.AddYears(-1);

        Assert.Equal(limit, FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, limit, Now).FedAt);
        var error = Assert.Throws<DomainRuleException>(
            () => FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, limit.AddSeconds(-1), Now));
        Assert.Equal("The feeding time is more than a year ago.", error.Message);
    }

    [Fact]
    public void UndoShouldKeepTheFirstMoment()
    {
        var record = FeedingRecord.Snack(Guid.NewGuid(), _animal, _user, Kibble, Now, Now);

        record.Undo(Now.AddMinutes(1));
        record.Undo(Now.AddMinutes(2));

        Assert.Equal(Now.AddMinutes(1), record.DeletedAt);
    }
}
