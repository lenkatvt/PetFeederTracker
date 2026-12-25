namespace PetFeeder.Api.Domain;

/// <summary>Checks that several entities share.</summary>
internal static class Guard
{
    public static string RequiredText(string? value, int maxLength, string name)
    {
        var text = value?.Trim() ?? "";
        if (text.Length == 0) throw new DomainRuleException($"{name} is required.");
        return WithinLength(text, maxLength, name);
    }

    public static string? OptionalText(string? value, int maxLength, string name)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : WithinLength(text, maxLength, name);
    }

    public static string TimeZone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !TimeZoneInfo.TryFindSystemTimeZoneById(value, out _))
            throw new DomainRuleException("The time zone is unknown.");
        return value;
    }

    private static string WithinLength(string text, int maxLength, string name) =>
        text.Length <= maxLength ? text : throw new DomainRuleException($"{name} has at most {maxLength} characters.");
}
