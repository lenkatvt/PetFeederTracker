using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record MemberDto(Guid UserId, string Name, GroupRole Role, bool IsMe, Guid? PhotoId);

/// <param name="Members">Owners first, then by name.</param>
/// <param name="InvitationsUntil">Until when an open link works. Null when there is none, or when the caller may not invite.</param>
public record GroupDto(
    Guid Id, string Name, bool CanInvite, bool CanManage, IReadOnlyList<MemberDto> Members, DateTime? InvitationsUntil)
{
    public static GroupDto From(SeenGroup seen)
    {
        var visible = seen.Visible;
        return new GroupDto(
            visible.Group.Id, visible.Group.Name, visible.CanInvite, visible.CanManage,
            visible.Group.Memberships
                .Select(m => new MemberDto(
                    m.UserId, seen.People[m.UserId].DisplayName, m.Role, m.UserId == visible.UserId,
                    seen.People[m.UserId].PhotoId))
                .OrderByDescending(m => m.Role).ThenBy(m => m.Name, StringComparer.InvariantCultureIgnoreCase)
                .ToList(),
            visible.CanInvite ? seen.InvitationsUntil : null);
    }
}

public record SaveGroupDto([Required, StringLength(Group.NameMaxLength)] string Name);

public record ChangeRoleDto([Required] GroupRole? Role);

/// <param name="Token">Only given here, once. The app makes a link of it.</param>
public record NewInvitationDto(string Token, DateTime ExpiresAt);

/// <summary>The token is in the body, because addresses end up in log files.</summary>
public record InvitationTokenDto([Required, StringLength(100)] string Token);

public record InvitationDto(Guid GroupId, string GroupName, bool AlreadyMember);

[ApiController]
public class GroupsController(GroupService groups) : ControllerBase
{
    [HttpGet("api/groups")]
    public async Task<IEnumerable<GroupDto>> List(CancellationToken cancellationToken) =>
        (await groups.ListAsync(User.ToCaller(), cancellationToken)).Select(GroupDto.From);

    [HttpPost("api/groups")]
    public async Task<GroupDto> Create(SaveGroupDto dto, CancellationToken cancellationToken) =>
        GroupDto.From(await groups.CreateAsync(User.ToCaller(), dto.Name, cancellationToken));

    [HttpPut("api/groups/{id:guid}")]
    public async Task<GroupDto> Rename(Guid id, SaveGroupDto dto, CancellationToken cancellationToken) =>
        GroupDto.From(await groups.RenameAsync(User.ToCaller(), id, dto.Name, cancellationToken));

    [HttpDelete("api/groups/{id:guid}")]
    public async Task<NoContentResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await groups.DeleteAsync(User.ToCaller(), id, cancellationToken);
        return NoContent();
    }

    [HttpPut("api/groups/{id:guid}/members/{userId:guid}")]
    public async Task<GroupDto> ChangeRole(
        Guid id, Guid userId, ChangeRoleDto dto, CancellationToken cancellationToken) =>
        GroupDto.From(await groups.ChangeRoleAsync(User.ToCaller(), id, userId, dto.Role!.Value, cancellationToken));

    /// <summary>Removes someone, or leaves the group with one's own id.</summary>
    [HttpDelete("api/groups/{id:guid}/members/{userId:guid}")]
    public async Task<NoContentResult> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await groups.RemoveMemberAsync(User.ToCaller(), id, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("api/groups/{id:guid}/invitations")]
    public async Task<NewInvitationDto> Invite(Guid id, CancellationToken cancellationToken)
    {
        var (token, expiresAt) = await groups.InviteAsync(User.ToCaller(), id, cancellationToken);
        return new NewInvitationDto(token, expiresAt);
    }

    /// <summary>All links of the group stop working.</summary>
    [HttpDelete("api/groups/{id:guid}/invitations")]
    public async Task<NoContentResult> WithdrawInvitations(Guid id, CancellationToken cancellationToken)
    {
        await groups.WithdrawInvitationsAsync(User.ToCaller(), id, cancellationToken);
        return NoContent();
    }

    /// <summary>Shows for which group a link is. Changes nothing.</summary>
    [HttpPost("api/invitations/view")]
    public async Task<InvitationDto> ViewInvitation(InvitationTokenDto dto, CancellationToken cancellationToken)
    {
        var seen = await groups.ViewInvitationAsync(User.ToCaller(), dto.Token, cancellationToken);
        return new InvitationDto(seen.GroupId, seen.GroupName, seen.AlreadyMember);
    }

    [HttpPost("api/invitations/accept")]
    public async Task<GroupDto> AcceptInvitation(InvitationTokenDto dto, CancellationToken cancellationToken) =>
        GroupDto.From(await groups.JoinAsync(User.ToCaller(), dto.Token, cancellationToken));
}
