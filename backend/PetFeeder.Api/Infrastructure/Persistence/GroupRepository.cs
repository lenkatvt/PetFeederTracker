using Microsoft.EntityFrameworkCore;
using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Api.Infrastructure.Persistence;

public class GroupRepository(PetFeederDbContext db) : IGroupRepository
{
    public async Task<IReadOnlyList<Group>> ListOfAsync(Guid userId, CancellationToken cancellationToken)
    {
        var groups = await Groups()
            .Where(g => g.Memberships.Any(m => m.UserId == userId))
            .ToListAsync(cancellationToken);
        return groups.OrderBy(g => g.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
    }

    public Task<Group?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Groups().SingleOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<Group?> FindByInvitationAsync(string tokenHash, CancellationToken cancellationToken) =>
        Groups().SingleOrDefaultAsync(g => g.Invitations.Any(i => i.TokenHash == tokenHash), cancellationToken);

    public void Add(Group group) => db.Groups.Add(group);

    public void Remove(Group group) => db.Groups.Remove(group);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task<T> ExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken) =>
        db.ExclusivelyAsync(work, cancellationToken);

    private IQueryable<Group> Groups() =>
        db.Groups.Include(g => g.Memberships).Include(g => g.Invitations).AsSplitQuery();
}
