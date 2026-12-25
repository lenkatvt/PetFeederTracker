using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Tests.Domain;

public class GroupTest
{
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
    public void ShouldNotChangeSomeoneOutsideTheGroup()
    {
        var group = Family();

        var error = Assert.Throws<DomainRuleException>(() => group.ChangeRole(_friend, GroupRole.Member));

        Assert.Equal("This person is not in the group.", error.Message);
    }
}
