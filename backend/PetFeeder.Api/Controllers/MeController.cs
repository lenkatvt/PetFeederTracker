using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Users;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record ProfileDto(Guid Id, string DisplayName, Language Language, Theme Theme, string TimeZone)
{
    public static ProfileDto From(UserProfile profile) =>
        new(profile.Id, profile.DisplayName, profile.Language, profile.Theme, profile.TimeZone);
}

public record ChangePreferencesDto(
    [Required, StringLength(UserProfile.DisplayNameMaxLength)] string DisplayName,
    [Required] Language? Language,
    [Required] Theme? Theme,
    [Required] string TimeZone)
{
    public ChangePreferencesCommand ToCommand() => new(DisplayName, Language!.Value, Theme!.Value, TimeZone);
}

/// <summary>The profile of the logged-in user.</summary>
[ApiController]
[Route("api/me")]
public class MeController(ProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<ProfileDto> Get(CancellationToken cancellationToken) =>
        ProfileDto.From(await profiles.GetOrRegisterAsync(User.ToCaller(), cancellationToken));

    [HttpPut]
    public async Task<ProfileDto> Change(ChangePreferencesDto dto, CancellationToken cancellationToken) =>
        ProfileDto.From(await profiles.ChangePreferencesAsync(User.ToCaller(), dto.ToCommand(), cancellationToken));
}
