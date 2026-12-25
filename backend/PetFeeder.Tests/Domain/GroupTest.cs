using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Tests.Domain;

public class GroupTest
{
    private static readonly DateTime Now = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _friend = Guid.NewGuid();

    private Group Family() => Group.Create("Family", _owner, "Europe/Brussels");

    [Fact]
    public void ShouldMakeTheCreatorOwner()
    {
        var group = Family();

        Assert.NotEqual(Guid.Empty, group.Id);
        Assert.Equal(("Family", "Europe/Brussels"), (group.Name, group.TimeZone));
        var membership = Assert.Single(group.Memberships);
        Assert.Equal((group.Id, _owner, GroupRole.Owner), (membership.GroupId, membership.UserId, membership.Role));
    }

    [Theory]
    [InlineData(" ", "Europe/Brussels", "The group name is required.")]
    [InlineData("Family", "Mars/Base", "The time zone is unknown.")]
    public void ShouldRefuseInvalidDetails(string name, string timeZone, string message)
    {
        var error = Assert.Throws<DomainRuleException>(() => Group.Create(name, _owner, timeZone));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void ShouldAddAMember()
    {
        var group = Family();

        group.AddMember(_friend, GroupRole.Member);

        Assert.Equal(GroupRole.Member, group.RoleOf(_friend));
        Assert.Null(group.RoleOf(Guid.NewGuid()));
    }

    [Fact]
    public void ShouldNotAddSomeoneTwice()
    {
        var group = Family();

        var error = Assert.Throws<DomainRuleException>(() => group.AddMember(_owner, GroupRole.Member));

        Assert.Equal("This person is already in the group.", error.Message);
        Assert.Equal(GroupRole.Owner, group.RoleOf(_owner));
    }

    [Fact]
    public void ShouldRefuseAnUnknownRole()
    {
        var group = Family();

        Assert.Equal("The role is unknown.",
            Assert.Throws<DomainRuleException>(() => group.AddMember(_friend, (GroupRole)9)).Message);
        Assert.Equal("The role is unknown.",
            Assert.Throws<DomainRuleException>(() => group.ChangeRole(_owner, (GroupRole)9)).Message);
    }

    [Fact]
    public void ShouldKeepAtLeastOneOwner()
    {
        var group = Family();
        group.AddMember(_friend, GroupRole.Manager);

        Assert.Equal("A group needs at least one owner.",
            Assert.Throws<DomainRuleException>(() => group.ChangeRole(_owner, GroupRole.Member)).Message);
        Assert.Equal("A group needs at least one owner.",
            Assert.Throws<DomainRuleException>(() => group.RemoveMember(_owner)).Message);
        Assert.Equal(GroupRole.Owner, group.RoleOf(_owner));
    }

    [Fact]
    public void ShouldLetTheOnlyOwnerStayOwner()
    {
        var group = Family();

        group.ChangeRole(_owner, GroupRole.Owner);

        Assert.Equal(GroupRole.Owner, group.RoleOf(_owner));
    }

    [Fact]
    public void ShouldLetAnOwnerLeaveWhenAnotherOwnerStays()
    {
        var group = Family();
        group.AddMember(_friend, GroupRole.Member);
        group.ChangeRole(_friend, GroupRole.Owner);

        group.RemoveMember(_owner);

        Assert.Null(group.RoleOf(_owner));
        Assert.Equal(GroupRole.Owner, group.RoleOf(_friend));
    }

    [Fact]
    public void ShouldRemoveAMember()
    {
        var group = Family();
        group.AddMember(_friend, GroupRole.Member);

        group.RemoveMember(_friend);

        Assert.Null(group.RoleOf(_friend));
    }

    [Fact]
    public void ShouldLetSomeoneJoinWithAnInvitation()
    {
        var group = Family();
        var token = group.Invite(Now);

        group.Join(token, _friend, Now.AddDays(7).AddSeconds(-1));

        Assert.Equal(GroupRole.Member, group.RoleOf(_friend));
        Assert.Equal(43, token.Length);
        Assert.NotEqual(token, Assert.Single(group.Invitations).TokenHash);
    }

    [Fact]
    public void ShouldKeepTheRoleOfWhoeverIsAlreadyIn()
    {
        var group = Family();

        group.Join(group.Invite(Now), _owner, Now);

        Assert.Equal(GroupRole.Owner, group.RoleOf(_owner));
        Assert.Single(group.Memberships);
    }

    [Fact]
    public void ShouldRefuseAnInvitationThatExpiredOrWasWithdrawn()
    {
        var group = Family();
        var token = group.Invite(Now);

        Assert.Throws<NotFoundException>(() => group.Join("something else", _friend, Now));
        Assert.Throws<NotFoundException>(() => group.Join(token, _friend, Now.AddDays(7)));
        group.WithdrawInvitations();
        var error = Assert.Throws<NotFoundException>(() => group.Join(token, _friend, Now));

        Assert.Equal("This invitation does not work any more.", error.Message);
        Assert.Null(group.RoleOf(_friend));
    }

    [Fact]
    public void ShouldKnowUntilWhenAnInvitationIsOpen()
    {
        var group = Family();
        Assert.Null(group.InvitationsUntil(Now));

        group.Invite(Now);
        group.Invite(Now.AddDays(2));

        Assert.Equal(Now.AddDays(9), group.InvitationsUntil(Now.AddDays(3)));
        Assert.Equal(2, group.Invitations.Count);
        Assert.Null(group.InvitationsUntil(Now.AddDays(9)));
        group.Invite(Now.AddDays(7));
        Assert.Equal(2, group.Invitations.Count); // the first one has expired and is gone
    }

    [Fact]
    public void ShouldRename()
    {
        var group = Family();

        group.Rename(" Teunis ");

        Assert.Equal("Teunis", group.Name);
        Assert.Equal("The group name is required.",
            Assert.Throws<DomainRuleException>(() => group.Rename(" ")).Message);
    }

    [Theory]
    [InlineData(GroupRole.Member, false, false)]
    [InlineData(GroupRole.Manager, true, false)]
    [InlineData(GroupRole.Owner, true, true)]
    public void RoleShouldDecideWhatAMemberMayDo(GroupRole role, bool invite, bool manage)
    {
        var group = Family();
        group.AddMember(_friend, role);

        var visible = VisibleGroup.Of(group, _friend);

        Assert.Equal((invite, manage), (visible.CanInvite, visible.CanManage));
        Assert.Equal(invite, Record.Exception(visible.RequireInvite) is null);
        Assert.Equal(manage, Record.Exception(visible.RequireManage) is null);
    }

    [Fact]
    public void ShouldNotExistForSomeoneOutsideIt()
    {
        Assert.Equal("This group does not exist.",
            Assert.Throws<NotFoundException>(() => VisibleGroup.Of(Family(), _friend)).Message);
        Assert.Throws<NotFoundException>(() => VisibleGroup.Of(null, _friend));
    }

    [Fact]
    public void ShouldKeepSomeoneOutWhoWasExpelled()
    {
        var group = Family();
        var token = group.Invite(Now);
        group.Join(token, _friend, Now);

        group.Expel(_friend);

        Assert.Null(group.RoleOf(_friend));
        Assert.Throws<NotFoundException>(() => group.Join(token, _friend, Now));
    }

    [Fact]
    public void ShouldNotChangeSomeoneOutsideTheGroup()
    {
        var group = Family();

        var error = Assert.Throws<DomainRuleException>(() => group.ChangeRole(_friend, GroupRole.Member));

        Assert.Equal("This person is not in the group.", error.Message);
    }
}
