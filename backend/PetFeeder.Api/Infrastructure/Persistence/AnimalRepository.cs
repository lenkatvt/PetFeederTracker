using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class AnimalRepository(PetFeederDbContext db) : IAnimalRepository
{
    public async Task<IReadOnlyList<VisibleAnimal>> ListVisibleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var animals = await VisibleTo(userId).ToListAsync(cancellationToken);

        // Sorted here, because SQLite puts "Zoë" before "anna".
        return animals.OrderBy(a => a.Animal.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
    }

    public Task<VisibleAnimal?> FindVisibleAsync(Guid animalId, Guid userId, CancellationToken cancellationToken) =>
        VisibleTo(userId, animalId).SingleOrDefaultAsync(cancellationToken);

    public void Add(Animal animal) => db.Animals.Add(animal);

    public void Remove(Animal animal) => db.Animals.Remove(animal);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    /// <summary>The only query that decides who sees which animal.</summary>
    private IQueryable<VisibleAnimal> VisibleTo(Guid userId, Guid? animalId = null) =>
        from animal in db.Animals.Include(a => a.Weights)
        where animalId == null || animal.Id == animalId
        let role = db.Set<GroupMembership>()
            .Where(m => m.GroupId == animal.GroupId && m.UserId == userId)
            .Select(m => (GroupRole?)m.Role)
            .FirstOrDefault()
        where animal.OwnerId == userId || role != null
        select new VisibleAnimal(animal, userId, role);
}
