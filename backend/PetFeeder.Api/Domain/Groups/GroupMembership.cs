namespace PetFeeder.Api.Domain.Groups;

public class GroupMembership
{
    public Guid GroupId { get; private set; }
    public Guid UserId { get; private set; }
    public GroupRole Role { get; internal set; }

    internal GroupMembership(Guid groupId, Guid userId, GroupRole role)
    {
        GroupId = groupId;
        UserId = userId;
        Role = role;
    }
}
