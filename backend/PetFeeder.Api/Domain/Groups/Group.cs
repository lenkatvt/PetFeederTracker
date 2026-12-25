namespace PetFeeder.Api.Domain.Groups;

public enum GroupRole { Member, Manager, Owner }

/// <summary>People who look after animals together. A group always has at least one owner.</summary>
public class Group
{
    public const int NameMaxLength = 50;

    private readonly List<GroupMembership> _memberships = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string TimeZone { get; private set; }
    public IReadOnlyCollection<GroupMembership> Memberships => _memberships.AsReadOnly();

    private Group(string name, string timeZone)
    {
        Name = name;
        TimeZone = timeZone;
    }

    public static Group Create(string name, Guid ownerId, string timeZone)
    {
        var group = new Group(Guard.RequiredText(name, NameMaxLength, "The group name"), Guard.TimeZone(timeZone))
        {
            Id = Guid.CreateVersion7()
        };
        group._memberships.Add(new GroupMembership(group.Id, ownerId, GroupRole.Owner));
        return group;
    }

    public GroupRole? RoleOf(Guid userId) => Find(userId)?.Role;

    public void AddMember(Guid userId, GroupRole role)
    {
        RequireKnown(role);
        if (Find(userId) is not null) throw new DomainRuleException("This person is already in the group.");
        _memberships.Add(new GroupMembership(Id, userId, role));
    }

    public void ChangeRole(Guid userId, GroupRole role)
    {
        RequireKnown(role);
        var membership = Require(userId);
        if (role != GroupRole.Owner) RequireAnotherOwner(membership);
        membership.Role = role;
    }

    public void RemoveMember(Guid userId)
    {
        var membership = Require(userId);
        RequireAnotherOwner(membership);
        _memberships.Remove(membership);
    }

    private GroupMembership? Find(Guid userId) => _memberships.SingleOrDefault(m => m.UserId == userId);

    private GroupMembership Require(Guid userId) =>
        Find(userId) ?? throw new DomainRuleException("This person is not in the group.");

    private void RequireAnotherOwner(GroupMembership leaving)
    {
        if (leaving.Role == GroupRole.Owner && _memberships.Count(m => m.Role == GroupRole.Owner) == 1)
            throw new DomainRuleException("A group needs at least one owner.");
    }

    private static void RequireKnown(GroupRole role)
    {
        if (!Enum.IsDefined(role)) throw new DomainRuleException("The role is unknown.");
    }
}
