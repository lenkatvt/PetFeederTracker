using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record ProfileDto(Guid Id, string DisplayName, Language Language, Theme Theme, string TimeZone, Guid? PhotoId)
{
    public static ProfileDto From(UserProfile profile) =>
        new(profile.Id, profile.DisplayName, profile.Language, profile.Theme, profile.TimeZone, profile.PhotoId);
}

public record ChangePreferencesDto(
    [Required, StringLength(UserProfile.DisplayNameMaxLength)] string DisplayName,
    [Required] Language? Language,
    [Required] Theme? Theme,
    [Required] string TimeZone)
{
    public ChangePreferencesCommand ToCommand() => new(DisplayName, Language!.Value, Theme!.Value, TimeZone);
}

/// <summary>The profile and the account of the logged-in user.</summary>
[ApiController]
[Route("api/me")]
public class MeController(ProfileService profiles, AccountService account) : ControllerBase
{
    [HttpGet]
    public async Task<ProfileDto> Get(CancellationToken cancellationToken) =>
        ProfileDto.From(await profiles.GetOrRegisterAsync(User.ToCaller(), cancellationToken));

    [HttpPut]
    public async Task<ProfileDto> Change(ChangePreferencesDto dto, CancellationToken cancellationToken) =>
        ProfileDto.From(await profiles.ChangePreferencesAsync(User.ToCaller(), dto.ToCommand(), cancellationToken));

    /// <summary>The body is the JPEG itself. The app makes it small before sending it.</summary>
    [HttpPut("photo")]
    [Consumes("image/jpeg")]
    [RequestSizeLimit(AnimalsController.MaxPhotoBytes)]
    public async Task<ProfileDto> ChangePhoto(CancellationToken cancellationToken)
    {
        using var jpeg = new MemoryStream();
        await Request.Body.CopyToAsync(jpeg, cancellationToken);
        return ProfileDto.From(await account.ChangePhotoAsync(User.ToCaller(), jpeg.ToArray(), cancellationToken));
    }

    [HttpDelete("photo")]
    public async Task<ProfileDto> RemovePhoto(CancellationToken cancellationToken) =>
        ProfileDto.From(await account.ChangePhotoAsync(User.ToCaller(), null, cancellationToken));

    /// <summary>Everything the app stores about the caller, photos included.</summary>
    [HttpGet("export")]
    public async Task<AccountExportDto> Export(CancellationToken cancellationToken) =>
        AccountExportDto.From(await account.ExportAsync(User.ToCaller(), cancellationToken));

    /// <summary>Cannot be undone. Answers 400 when the caller is the only owner of a group with other people.</summary>
    [HttpDelete]
    public async Task<NoContentResult> Delete(CancellationToken cancellationToken)
    {
        await account.DeleteAsync(User.ToCaller(), cancellationToken);
        return NoContent();
    }

    /// <summary>The photo of the caller, or of someone in one of their groups.</summary>
    [HttpGet("/api/users/{userId:guid}/photo")]
    public async Task<FileStreamResult> GetPhoto(Guid userId, CancellationToken cancellationToken) =>
        File(await account.OpenPhotoAsync(User.ToCaller(), userId, cancellationToken), "image/jpeg");
}
