using System.Buffers.Text;
using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Reminders;

namespace PetFeeder.Tests.Domain;

public class ReminderTest
{
    private static readonly DateTime Planned = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string[] Hosts = ["fcm.test", ".push.test"];
    private static readonly string Key = Base64Url.EncodeToString(new byte[65]);
    private static readonly string Secret = Base64Url.EncodeToString(new byte[16]);

    private readonly Guid _user = Guid.NewGuid();

    private static DayMoment Moment(FeedingStatus status = FeedingStatus.Planned)
    {
        var details = new FeedingMomentDetails(
            Weekdays.EveryDay, new TimeOnly(12, 0), new Portion("Kibble", 60, FoodUnit.Gram));
        var schedule = FeedingSchedule.Start(Guid.NewGuid(), [details], Planned.AddDays(-1));
        return new DayMoment(schedule.Moments.Single(), Planned, [], status);
    }

    private ReminderSetting Setting() => new(_user, Guid.NewGuid());

    // Fifteen minutes before and thirty minutes after, each for a quarter of an hour.
    [Theory]
    [InlineData(-16, null)]
    [InlineData(-15, ReminderKind.Upcoming)]
    [InlineData(-1, ReminderKind.Upcoming)]
    [InlineData(0, null)]
    [InlineData(29, null)]
    [InlineData(30, ReminderKind.Overdue)]
    [InlineData(44, ReminderKind.Overdue)]
    [InlineData(45, null)]
    public void ShouldFollowTheClockByDefault(int minutes, ReminderKind? expected) =>
        Assert.Equal(expected, Setting().DueAt(Moment(), null, Planned.AddMinutes(minutes)));

    [Theory]
    [InlineData(FeedingStatus.Completed, null)]
    [InlineData(FeedingStatus.Partial, ReminderKind.Overdue)]
    public void ShouldStopOnlyWhenEverythingWasGiven(FeedingStatus status, ReminderKind? expected) =>
        Assert.Equal(expected, Setting().DueAt(Moment(status), null, Planned.AddMinutes(30)));

    [Fact]
    public void ShouldRemindOnlyTheAssignedPersonInAdvance()
    {
        var other = Guid.NewGuid();

        Assert.Equal(ReminderKind.Upcoming, Setting().DueAt(Moment(), _user, Planned.AddMinutes(-15)));
        Assert.Null(Setting().DueAt(Moment(), other, Planned.AddMinutes(-15)));
        Assert.Equal(ReminderKind.Overdue, Setting().DueAt(Moment(), other, Planned.AddMinutes(30)));
    }

    [Fact]
    public void ShouldFollowTheChosenMinutes()
    {
        var setting = Setting();
        setting.Change(0, 5);

        Assert.Null(setting.DueAt(Moment(), null, Planned.AddMinutes(-1)));
        Assert.Equal(ReminderKind.Upcoming, setting.DueAt(Moment(), null, Planned));
        Assert.Equal(ReminderKind.Overdue, setting.DueAt(Moment(), null, Planned.AddMinutes(5)));
    }

    [Fact]
    public void ShouldStayQuietWhenTurnedOff()
    {
        var setting = Setting();
        setting.Change(null, null);

        Assert.Null(setting.DueAt(Moment(), null, Planned.AddMinutes(-15)));
        Assert.Null(setting.DueAt(Moment(), null, Planned.AddMinutes(30)));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(120, 240)]
    public void ShouldAcceptSensibleMinutes(int before, int after)
    {
        var setting = Setting();
        setting.Change(before, after);
        Assert.Equal((before, after), (setting.MinutesBefore, setting.OverdueAfterMinutes));
    }

    [Theory]
    [InlineData(-1, 30, "in advance")]
    [InlineData(121, 30, "in advance")]
    [InlineData(15, 4, "missed")]
    [InlineData(15, 241, "missed")]
    public void ShouldRefuseOtherMinutes(int before, int after, string reason)
    {
        var setting = Setting();
        Assert.Contains(reason, Assert.Throws<DomainRuleException>(() => setting.Change(before, after)).Message);
        Assert.Equal((15, 30), (setting.MinutesBefore, setting.OverdueAfterMinutes));
    }

    [Theory]
    [InlineData("https://fcm.test/send/1")]
    [InlineData("https://FCM.test/send/1")]
    [InlineData("https://web.push.test/1")]
    public void ShouldAcceptKnownPushServices(string endpoint) =>
        Assert.Equal(endpoint, PushSubscription.Create(endpoint, Hosts).Endpoint);

    // Otherwise the server could be used to reach machines in its own network.
    [Theory]
    [InlineData("http://fcm.test/1")]
    [InlineData("https://fcm.test:8080/1")]
    [InlineData("https://me@fcm.test/1")]
    [InlineData("https://localhost/1")]
    [InlineData("https://evilfcm.test/1")]
    [InlineData("https://fcm.test.evil.test/1")]
    [InlineData("https://a.fcm.test/1")]
    [InlineData("https://push.test/1")]
    [InlineData("/send/1")]
    [InlineData("")]
    public void ShouldRefuseOtherAddresses(string endpoint) =>
        Assert.Contains("not supported",
            Assert.Throws<DomainRuleException>(() => PushSubscription.Create(endpoint, Hosts)).Message);

    [Fact]
    public void ShouldLimitTheLengthOfAnAddress()
    {
        var longest = "https://fcm.test/".PadRight(PushSubscription.EndpointMaxLength, 'a');

        Assert.Equal(longest, PushSubscription.Create(longest, Hosts).Endpoint);
        Assert.Throws<DomainRuleException>(() => PushSubscription.Create(longest + "a", Hosts));
    }

    [Fact]
    public void ShouldGiveTheDeviceToWhoeverLogsIn()
    {
        var device = PushSubscription.Create("https://fcm.test/1", Hosts);
        device.Use(Guid.NewGuid(), Key, Secret, Planned.AddDays(-1));

        device.Use(_user, Key, Secret, Planned);

        Assert.Equal((_user, Key, Secret, Planned), (device.UserId, device.PublicKey, device.AuthSecret, device.SavedAt));
    }

    [Fact]
    public void ShouldRefuseWrongKeys()
    {
        var device = PushSubscription.Create("https://fcm.test/1", Hosts);

        Assert.Contains("not valid",
            Assert.Throws<DomainRuleException>(() => device.Use(_user, Secret, Secret, Planned)).Message);
        Assert.Throws<DomainRuleException>(() => device.Use(_user, Key, Key, Planned));
        Assert.Throws<DomainRuleException>(() => device.Use(_user, "not a key!", Secret, Planned));
    }
}
