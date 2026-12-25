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

    public async Task<IReadOnlyDictionary<Guid, string>> ListTimeZonesAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken) =>
        await db.Animals
            .Where(a => animalIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                TimeZone = db.Groups.Where(g => g.Id == a.GroupId).Select(g => g.TimeZone).FirstOrDefault()
                    ?? db.UserProfiles.Where(u => u.Id == a.OwnerId).Select(u => u.TimeZone).First()
            })
            .ToDictionaryAsync(a => a.Id, a => a.TimeZone, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, string>>> ListPeopleAsync(
        IReadOnlyCollection<Guid> animalIds, CancellationToken cancellationToken)
    {
        var found = await (
            from animal in db.Animals
            where animalIds.Contains(animal.Id)
            from user in db.UserProfiles
            where user.Id == animal.OwnerId
                || db.Set<GroupMembership>().Any(m => m.GroupId == animal.GroupId && m.UserId == user.Id)
            select new { AnimalId = animal.Id, user.Id, user.DisplayName })
            .ToListAsync(cancellationToken);
        return found.GroupBy(p => p.AnimalId).ToDictionary(
            g => g.Key, IReadOnlyDictionary<Guid, string> (g) => g.ToDictionary(p => p.Id, p => p.DisplayName));
    }

    public async Task<IReadOnlyList<Animal>> ListOwnedAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Animals.Include(a => a.Weights).Where(a => a.OwnerId == ownerId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Animal>> ListSharedAsync(Guid groupId, CancellationToken cancellationToken) =>
        await db.Animals.Where(a => a.GroupId == groupId).ToListAsync(cancellationToken);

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
