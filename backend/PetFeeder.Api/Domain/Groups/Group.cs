namespace PetFeeder.Api.Domain.Groups;

public enum GroupRole { Member, Manager, Owner }

/// <summary>People who look after animals together. A group always has at least one owner.</summary>
public class Group
{
    public const int NameMaxLength = 50;

    public const string InvitationNotValid = "This invitation does not work any more.";

    private readonly List<GroupMembership> _memberships = [];
    private readonly List<GroupInvitation> _invitations = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string TimeZone { get; private set; }
    public IReadOnlyCollection<GroupMembership> Memberships => _memberships.AsReadOnly();
    public IReadOnlyCollection<GroupInvitation> Invitations => _invitations.AsReadOnly();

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

    public void Rename(string name) => Name = Guard.RequiredText(name, NameMaxLength, "The group name");

    /// <summary>Makes a link and returns its token. Earlier links keep working until they expire.</summary>
    public string Invite(DateTime now)
    {
        _invitations.RemoveAll(i => !i.IsValidAt(now));
        var token = GroupInvitation.NewToken();
        _invitations.Add(new GroupInvitation(GroupInvitation.Hash(token), Id, now + GroupInvitation.Validity));
        return token;
    }

    public void WithdrawInvitations() => _invitations.Clear();

    /// <summary>When the last open invitation expires, or null when there is none.</summary>
    public DateTime? InvitationsUntil(DateTime now) =>
        _invitations.Where(i => i.IsValidAt(now)).Max(i => (DateTime?)i.ExpiresAt);

    public void RequireInvitation(string token, DateTime now)
    {
        var hash = GroupInvitation.Hash(token);
        if (!_invitations.Any(i => i.TokenHash == hash && i.IsValidAt(now)))
            throw new NotFoundException(InvitationNotValid);
    }

    /// <summary>Lets someone in as a member. Whoever is in already keeps their role.</summary>
    public void Join(string token, Guid userId, DateTime now)
    {
        RequireInvitation(token, now);
        if (Find(userId) is null) AddMember(userId, GroupRole.Member);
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

    /// <summary>Removes someone against their will. They may still have a link, so all links stop working.</summary>
    public void Expel(Guid userId)
    {
        RemoveMember(userId);
        WithdrawInvitations();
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
