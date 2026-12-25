namespace PetFeeder.Api.Domain.Animals;

public enum Sex { Unknown, Female, Male }

/// <summary>What the user fills in about an animal.</summary>
public record AnimalDetails(
    string Name,
    string SpeciesCode,
    DateOnly? BirthDate = null,
    Sex Sex = Sex.Unknown,
    string? Colors = null,
    string? Breed = null,
    string? Notes = null,
    string? MedicalNotes = null);

/// <summary>An animal is private to its owner, unless it is shared with one group.</summary>
public class Animal
{
    public static readonly DateOnly EarliestBirthDate = new(1900, 1, 1);
    public const int NameMaxLength = 50;
    public const int ShortTextMaxLength = 100;
    public const int NotesMaxLength = 1000;

    private readonly List<WeightMeasurement> _weights = [];

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? GroupId { get; private set; }
    public string Name { get; private set; } = "";

    /// <summary>Refers to a species file, not to a table, so a new species needs no database change.</summary>
    public string SpeciesCode { get; private set; } = "";

    public DateOnly? BirthDate { get; private set; }
    public Sex Sex { get; private set; }
    public string? Colors { get; private set; }
    public string? Breed { get; private set; }
    public string? Notes { get; private set; }
    public string? MedicalNotes { get; private set; }
    public Guid? PhotoId { get; private set; }
    public IReadOnlyCollection<WeightMeasurement> Weights => _weights.AsReadOnly();

    private Animal(Guid ownerId) => OwnerId = ownerId;

    public static Animal Create(Guid ownerId, AnimalDetails details, DateOnly today)
    {
        var animal = new Animal(ownerId) { Id = Guid.CreateVersion7() };
        animal.ChangeDetails(details, today);
        return animal;
    }

    public void ChangeDetails(AnimalDetails details, DateOnly today)
    {
        var name = Guard.RequiredText(details.Name, NameMaxLength, "The name");
        var speciesCode = Guard.RequiredText(details.SpeciesCode, ShortTextMaxLength, "The species");
        if (details.BirthDate > today) throw new DomainRuleException("The birth date cannot be in the future.");
        // Older than any animal, so a year like 0020 is a typing mistake.
        if (details.BirthDate < EarliestBirthDate)
            throw new DomainRuleException("The birth date is too long ago.");
        if (!Enum.IsDefined(details.Sex)) throw new DomainRuleException("The sex is unknown.");
        var colors = Guard.OptionalText(details.Colors, ShortTextMaxLength, "The colors");
        var breed = Guard.OptionalText(details.Breed, ShortTextMaxLength, "The breed");
        var notes = Guard.OptionalText(details.Notes, NotesMaxLength, "The notes");
        var medicalNotes = Guard.OptionalText(details.MedicalNotes, NotesMaxLength, "The medical notes");

        (Name, SpeciesCode, BirthDate, Sex) = (name, speciesCode, details.BirthDate, details.Sex);
        (Colors, Breed, Notes, MedicalNotes) = (colors, breed, notes, medicalNotes);
    }

    /// <summary>Returns the photo that is no longer used, so its file can be deleted.</summary>
    public Guid? ChangePhoto(Guid? photoId)
    {
        var previous = PhotoId;
        PhotoId = photoId;
        return previous;
    }

    public void ShareWith(Guid groupId) => GroupId = groupId;

    public void MakePrivate() => GroupId = null;

    /// <summary>Keeps one weight per day; measuring again on the same day corrects it.</summary>
    public void RecordWeight(int grams, DateOnly measuredOn, DateOnly today)
    {
        if (grams <= 0) throw new DomainRuleException("The weight must be more than 0 grams.");
        if (measuredOn > today) throw new DomainRuleException("The weighing date cannot be in the future.");

        _weights.RemoveAll(w => w.MeasuredOn == measuredOn);
        _weights.Add(new WeightMeasurement(Id, measuredOn, grams));
    }

    public WeightMeasurement? CurrentWeight => _weights.MaxBy(w => w.MeasuredOn);
}
