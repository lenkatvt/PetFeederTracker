namespace PetFeeder.Api.Domain.Animals;

public record LocalizedText(string Nl, string En);

public record Species(string Code, LocalizedText Name);

/// <summary>The species a user can choose from.</summary>
public interface ISpeciesCatalog
{
    IReadOnlyCollection<Species> All { get; }

    bool Contains(string code);
}
