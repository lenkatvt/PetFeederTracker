using System.Globalization;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

/// <summary>Writes notifications in the language of the user. All other texts are in the app itself.</summary>
public static class ReminderText
{
    private static readonly CultureInfo Dutch = CultureInfo.GetCultureInfo("nl-BE");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

    /// <param name="moments">What is still to be given at one time.</param>
    /// <param name="assignedName">Whose turn it was, when that is someone else.</param>
    public static Notification For(
        Language language, Animal animal, IReadOnlyCollection<DayMoment> moments, ReminderKind kind,
        string? assignedName)
    {
        var isDutch = language == Language.Dutch;
        var time = moments.First().Moment.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
        var food = string.Join(isDutch ? " en " : " and ", moments.Select(m => Describe(m, isDutch)));
        var name = animal.Name;

        if (kind == ReminderKind.Upcoming)
            return Create(isDutch ? $"{name} krijgt eten om {time}" : $"{name} gets food at {time}", food);

        var isPartial = moments.Any(m => m.Given > 0);
        var title = (isDutch, isPartial) switch
        {
            (true, false) => $"{name} is nog niet gevoederd",
            (true, true) => $"{name} kreeg nog niet alles",
            (false, false) => $"{name} has not been fed yet",
            (false, true) => $"{name} did not get everything yet"
        };
        var body = isDutch ? $"{food}, gepland om {time}." : $"{food}, planned at {time}.";
        if (assignedName is not null) body += isDutch ? $" {assignedName} was aan de beurt." : $" It was {assignedName}'s turn.";
        return Create(title, body);

        Notification Create(string heading, string text) =>
            new(heading, text, $"/animals/{animal.Id}", $"feeding-{animal.Id}");
    }

    public static Notification Test(Language language) => language == Language.Dutch
        ? new Notification("Meldingen werken", "Zo ziet een herinnering eruit.", "/settings", "test")
        : new Notification("Notifications work", "This is what a reminder looks like.", "/settings", "test");

    private static string Describe(DayMoment moment, bool isDutch)
    {
        var portion = moment.Moment.Portion;
        var left = portion.Amount - moment.Given;
        var unit = (portion.Unit, isDutch) switch
        {
            (FoodUnit.Gram, _) => "g",
            (FoodUnit.Milliliter, _) => "ml",
            (_, true) => left == 1 ? "stuk" : "stuks",
            (_, false) => left == 1 ? "piece" : "pieces"
        };
        return $"{left.ToString("0.###", isDutch ? Dutch : English)} {unit} {portion.FoodType}";
    }
}
