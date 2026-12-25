namespace PetFeeder.Api.Domain.Animals;

/// <summary>The species a user can choose from.</summary>
public interface ISpeciesCatalog
{
    IReadOnlyCollection<Species> All { get; }

    Species? Find(string code);

    bool Contains(string code) => Find(code) is not null;
}
