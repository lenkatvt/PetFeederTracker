namespace PetFeeder.Api.Domain.Animals;

public record LocalizedText(string Nl, string En);

/// <summary>A species with general advice. Every piece of advice names the sources it comes from.</summary>
public record Species(
    string Code, LocalizedText Name, DateOnly LastReviewed, SpeciesSections Sections, IReadOnlyList<Source> Sources);

public record SpeciesSections(
    IReadOnlyList<Advice> General,
    IReadOnlyList<Advice> Feeding,
    IReadOnlyList<Advice> Avoid,
    IReadOnlyList<Advice> Attention,
    IReadOnlyList<Advice> Care)
{
    public IEnumerable<Advice> All() => [.. General, .. Feeding, .. Avoid, .. Attention, .. Care];
}

public record Advice(LocalizedText Text, IReadOnlyList<string> SourceIds);

public record Source(string Id, string Title, string Publisher, Uri Url);
