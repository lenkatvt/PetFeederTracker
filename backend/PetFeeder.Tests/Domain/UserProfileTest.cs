using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Tests.Domain;

public class UserProfileTest
{
    [Fact]
    public void ShouldRegisterWithDefaults()
    {
        var profile = UserProfile.Register("subject-1", " bob ");

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal("subject-1", profile.IdentitySubject);
        Assert.Equal("bob", profile.DisplayName);
        Assert.Equal(Language.Dutch, profile.Language);
        Assert.Equal(Theme.System, profile.Theme);
        Assert.Equal("Europe/Brussels", profile.TimeZone);
    }

    [Fact]
    public void ShouldShortenALongLoginName()
    {
        var profile = UserProfile.Register("subject-1", new string('a', 51));

        Assert.Equal(new string('a', 50), profile.DisplayName);
    }

    [Theory]
    [InlineData("", "bob", "The identity is required.")]
    [InlineData("subject-1", "  ", "The name is required.")]
    public void ShouldNotRegisterWithoutIdentityOrName(string subject, string name, string message)
    {
        var error = Assert.Throws<DomainRuleException>(() => UserProfile.Register(subject, name));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void ShouldChangePreferences()
    {
        var profile = UserProfile.Register("subject-1", "bob");
        var name = new string('b', 50);

        profile.ChangePreferences(name, Language.English, Theme.Dark, "America/New_York");

        Assert.Equal(name, profile.DisplayName);
        Assert.Equal(Language.English, profile.Language);
        Assert.Equal(Theme.Dark, profile.Theme);
        Assert.Equal("America/New_York", profile.TimeZone);
    }

    [Theory]
    [InlineData("", Language.English, Theme.Dark, "Europe/Paris", "The name is required.")]
    [InlineData("Bob", (Language)9, Theme.Dark, "Europe/Paris", "The language is unknown.")]
    [InlineData("Bob", Language.English, (Theme)9, "Europe/Paris", "The theme is unknown.")]
    [InlineData("Bob", Language.English, Theme.Dark, "Mars/Base", "The time zone is unknown.")]
    [InlineData("Bob", Language.English, Theme.Dark, " ", "The time zone is unknown.")]
    public void ShouldRefuseInvalidPreferencesAndChangeNothing(
        string name, Language language, Theme theme, string timeZone, string message)
    {
        var profile = UserProfile.Register("subject-1", "bob");

        var error = Assert.Throws<DomainRuleException>(
            () => profile.ChangePreferences(name, language, theme, timeZone));

        Assert.Equal(message, error.Message);
        Assert.Equal(("bob", Language.Dutch, Theme.System, "Europe/Brussels"),
            (profile.DisplayName, profile.Language, profile.Theme, profile.TimeZone));
    }

    [Fact]
    public void ShouldRefuseATooLongName()
    {
        var profile = UserProfile.Register("subject-1", "bob");

        var error = Assert.Throws<DomainRuleException>(
            () => profile.ChangePreferences(new string('b', 51), Language.Dutch, Theme.Light, "Europe/Paris"));

        Assert.Equal("The name has at most 50 characters.", error.Message);
    }
}
