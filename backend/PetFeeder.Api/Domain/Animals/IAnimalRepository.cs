namespace PetFeeder.Api.Domain.Animals;

public interface IAnimalRepository
{
    /// <summary>The user's own animals and those of their groups, by name.</summary>
    Task<IReadOnlyList<VisibleAnimal>> ListVisibleAsync(Guid userId, CancellationToken cancellationToken);

    Task<VisibleAnimal?> FindVisibleAsync(Guid animalId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The time zone in which each animal is fed: that of its group, or of its owner.</summary>
    Task<IReadOnlyDictionary<Guid, string>> ListTimeZonesAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken);

    /// <summary>For each animal the people who look after it, with their names: its owner and its group.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, string>>> ListPeopleAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<Animal>> ListOwnedAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Animal>> ListSharedAsync(Guid groupId, CancellationToken cancellationToken);

    void Add(Animal animal);

    void Remove(Animal animal);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
