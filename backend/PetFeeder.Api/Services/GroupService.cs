using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

/// <param name="People">The profile of every member.</param>
/// <param name="InvitationsUntil">When the last open invitation expires, or null when there is none.</param>
public record SeenGroup(VisibleGroup Visible, IReadOnlyDictionary<Guid, UserProfile> People, DateTime? InvitationsUntil);

public record SeenInvitation(Guid GroupId, string GroupName, bool AlreadyMember);

public class GroupService(
    ProfileService profiles, IGroupRepository groups, IAnimalRepository animals, IUserProfileRepository users,
    TimeProvider time)
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<SeenGroup>> ListAsync(CallerIdentity caller, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var found = await groups.ListOfAsync(user.Id, cancellationToken);
        return await SeeAsync(user.Id, found, cancellationToken);
    }

    public async Task<SeenGroup> CreateAsync(CallerIdentity caller, string name, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var group = Group.Create(name, user.Id, user.TimeZone);
        groups.Add(group);
        await groups.SaveChangesAsync(cancellationToken);
        return await SeeAsync(user.Id, group, cancellationToken);
    }

    public Task<SeenGroup> RenameAsync(
        CallerIdentity caller, Guid id, string name, CancellationToken cancellationToken) =>
        ChangeAsync(caller, id, visible =>
        {
            visible.RequireManage();
            visible.Group.Rename(name);
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>The animals stay with their owners and become private.</summary>
    public Task DeleteAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken) =>
        ChangeAsync(caller, id, async visible =>
        {
            visible.RequireManage();
            foreach (var animal in await animals.ListSharedAsync(id, cancellationToken)) animal.MakePrivate();
            groups.Remove(visible.Group);
        }, cancellationToken);

    public Task<SeenGroup> ChangeRoleAsync(
        CallerIdentity caller, Guid id, Guid memberId, GroupRole role, CancellationToken cancellationToken) =>
        ChangeAsync(caller, id, visible =>
        {
            visible.RequireManage();
            visible.Group.ChangeRole(memberId, role);
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>Removes someone, or lets the caller leave. Their own animals go with them and become private.</summary>
    public Task RemoveMemberAsync(
        CallerIdentity caller, Guid id, Guid memberId, CancellationToken cancellationToken) =>
        ChangeAsync(caller, id, async visible =>
        {
            if (memberId == visible.UserId)
            {
                visible.Group.RemoveMember(memberId);
            }
            else
            {
                visible.RequireManage();
                visible.Group.Expel(memberId);
            }

            var shared = await animals.ListSharedAsync(id, cancellationToken);
            foreach (var animal in shared.Where(a => a.OwnerId == memberId)) animal.MakePrivate();
        }, cancellationToken);

    /// <summary>Returns the token for the link. It cannot be read again later.</summary>
    public async Task<(string Token, DateTime ExpiresAt)> InviteAsync(
        CallerIdentity caller, Guid id, CancellationToken cancellationToken)
    {
        (string, DateTime) created = default;
        await ChangeAsync(caller, id, visible =>
        {
            visible.RequireInvite();
            var now = Now;
            created = (visible.Group.Invite(now), now + GroupInvitation.Validity);
            return Task.CompletedTask;
        }, cancellationToken);
        return created;
    }

    public Task WithdrawInvitationsAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken) =>
        ChangeAsync(caller, id, visible =>
        {
            visible.RequireInvite();
            visible.Group.WithdrawInvitations();
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>What someone sees before deciding to join.</summary>
    public async Task<SeenInvitation> ViewInvitationAsync(
        CallerIdentity caller, string token, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var group = await FindInvitedAsync(token, cancellationToken);
        group.RequireInvitation(token, Now);
        return new SeenInvitation(group.Id, group.Name, group.RoleOf(user.Id) is not null);
    }

    public async Task<SeenGroup> JoinAsync(
        CallerIdentity caller, string token, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var group = await groups.ExclusivelyAsync(async () =>
        {
            var invited = await FindInvitedAsync(token, cancellationToken);
            invited.Join(token, user.Id, Now);
            await groups.SaveChangesAsync(cancellationToken);
            return invited;
        }, cancellationToken);
        return await SeeAsync(user.Id, group, cancellationToken);
    }

    private async Task<Group> FindInvitedAsync(string token, CancellationToken cancellationToken) =>
        await groups.FindByInvitationAsync(GroupInvitation.Hash(token), cancellationToken)
        ?? throw new NotFoundException(Group.InvitationNotValid);

    private async Task<SeenGroup> ChangeAsync(
        CallerIdentity caller, Guid id, Func<VisibleGroup, Task> change, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var visible = await groups.ExclusivelyAsync(async () =>
        {
            var found = VisibleGroup.Of(await groups.FindAsync(id, cancellationToken), user.Id);
            await change(found);
            await groups.SaveChangesAsync(cancellationToken);
            return found;
        }, cancellationToken);

        // The role may have changed, and someone who left still gets an answer.
        return await SeeAsync(
            visible with { Role = visible.Group.RoleOf(user.Id) ?? visible.Role }, cancellationToken);
    }

    private Task<SeenGroup> SeeAsync(Guid userId, Group group, CancellationToken cancellationToken) =>
        SeeAsync(VisibleGroup.Of(group, userId), cancellationToken);

    private async Task<SeenGroup> SeeAsync(VisibleGroup visible, CancellationToken cancellationToken) =>
        (await SeeAsync([visible], cancellationToken)).Single();

    private Task<IReadOnlyList<SeenGroup>> SeeAsync(
        Guid userId, IReadOnlyCollection<Group> found, CancellationToken cancellationToken) =>
        SeeAsync(found.Select(g => VisibleGroup.Of(g, userId)).ToList(), cancellationToken);

    private async Task<IReadOnlyList<SeenGroup>> SeeAsync(
        IReadOnlyCollection<VisibleGroup> found, CancellationToken cancellationToken)
    {
        var people = found.SelectMany(v => v.Group.Memberships).Select(m => m.UserId).Distinct().ToList();
        var profilesById = await users.ListAsync(people, cancellationToken);
        return found.Select(v => new SeenGroup(v, profilesById, v.Group.InvitationsUntil(Now))).ToList();
    }
}
