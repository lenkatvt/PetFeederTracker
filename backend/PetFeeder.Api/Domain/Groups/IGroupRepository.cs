namespace PetFeeder.Api.Domain.Groups;

public interface IGroupRepository
{
    /// <summary>The groups this user is in, by name.</summary>
    Task<IReadOnlyList<Group>> ListOfAsync(Guid userId, CancellationToken cancellationToken);

    Task<Group?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The group with this invitation, also when the invitation has expired.</summary>
    Task<Group?> FindByInvitationAsync(string tokenHash, CancellationToken cancellationToken);

    void Add(Group group);

    void Remove(Group group);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs the work while nobody else can write, so two owners cannot both step down at the same time.
    /// Load the group inside the work.
    /// </summary>
    Task<T> ExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);
}
