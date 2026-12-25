namespace PetFeeder.Api.Domain.Users;

public enum Language { Dutch, English }

public enum Theme { System, Light, Dark }

/// <summary>Someone who uses the app. Login details stay with the identity provider.</summary>
public class UserProfile
{
    public const int DisplayNameMaxLength = 50;
    public const string DefaultTimeZone = "Europe/Brussels";

    public Guid Id { get; private set; }

    /// <summary>The user's id at the identity provider (the "sub" claim).</summary>
    public string IdentitySubject { get; private set; }

    public string DisplayName { get; private set; }
    public Guid? PhotoId { get; private set; }
    public Language Language { get; private set; }
    public Theme Theme { get; private set; }
    public string TimeZone { get; private set; }

    private UserProfile(string identitySubject, string displayName, string timeZone)
    {
        IdentitySubject = identitySubject;
        DisplayName = displayName;
        TimeZone = timeZone;
    }

    public static UserProfile Register(string identitySubject, string loginName)
    {
        if (string.IsNullOrWhiteSpace(identitySubject)) throw new DomainRuleException("The identity is required.");

        // A login name may be longer than a display name; the user can change it later.
        var name = Guard.RequiredText(loginName, int.MaxValue, "The name");
        if (name.Length > DisplayNameMaxLength) name = name[..DisplayNameMaxLength].Trim();
        return new UserProfile(identitySubject, name, DefaultTimeZone) { Id = Guid.CreateVersion7() };
    }

    /// <summary>Returns the photo that is no longer used, so its file can be deleted.</summary>
    public Guid? ChangePhoto(Guid? photoId)
    {
        var previous = PhotoId;
        PhotoId = photoId;
        return previous;
    }

    public void ChangePreferences(string displayName, Language language, Theme theme, string timeZone)
    {
        var newName = Guard.RequiredText(displayName, DisplayNameMaxLength, "The name");
        if (!Enum.IsDefined(language)) throw new DomainRuleException("The language is unknown.");
        if (!Enum.IsDefined(theme)) throw new DomainRuleException("The theme is unknown.");
        var newTimeZone = Guard.TimeZone(timeZone);

        DisplayName = newName;
        Language = language;
        Theme = theme;
        TimeZone = newTimeZone;
    }
}
