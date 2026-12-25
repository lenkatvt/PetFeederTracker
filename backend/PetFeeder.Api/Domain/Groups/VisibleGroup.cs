namespace PetFeeder.Api.Domain.Groups;

/// <summary>A group as one of its members sees it.</summary>
public record VisibleGroup(Group Group, Guid UserId, GroupRole Role)
{
    public bool CanInvite => Role is GroupRole.Manager or GroupRole.Owner;

    public bool CanManage => Role is GroupRole.Owner;

    /// <summary>Someone who is not in the group may not know that it exists.</summary>
    public static VisibleGroup Of(Group? group, Guid userId) =>
        group?.RoleOf(userId) is { } role
            ? new VisibleGroup(group, userId, role)
            : throw new NotFoundException("This group does not exist.");

    public void RequireInvite()
    {
        if (!CanInvite) throw new NotAllowedException("You may not invite people.");
    }

    public void RequireManage()
    {
        if (!CanManage) throw new NotAllowedException("Only an owner of the group may do this.");
    }
}
