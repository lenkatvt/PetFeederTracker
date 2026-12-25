namespace PetFeeder.Api.Domain.Animals;

public interface IAnimalRepository
{
    /// <summary>The user's own animals and those of their groups, by name.</summary>
    Task<IReadOnlyList<VisibleAnimal>> ListVisibleAsync(Guid userId, CancellationToken cancellationToken);

    Task<VisibleAnimal?> FindVisibleAsync(Guid animalId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The time zone in which each animal is fed: that of its group, or of its owner.</summary>
    Task<IReadOnlyDictionary<Guid, string>> ListTimeZonesAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken);

    void Add(Animal animal);

    void Remove(Animal animal);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
