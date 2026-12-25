using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Reminders;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

/// <param name="MinutesBefore">Null for no reminder in advance.</param>
/// <param name="OverdueAfterMinutes">Null for no message about a missed feeding.</param>
public record ReminderDto(int? MinutesBefore, int? OverdueAfterMinutes)
{
    public static ReminderDto From(ReminderSetting setting) => new(setting.MinutesBefore, setting.OverdueAfterMinutes);
}

public record PushKeyDto(string PublicKey);

/// <summary>As the browser gives it.</summary>
public record SaveDeviceDto(
    [Required, StringLength(PushSubscription.EndpointMaxLength)] string Endpoint,
    [Required, StringLength(200)] string P256dh,
    [Required, StringLength(200)] string Auth);

/// <summary>In the body, because the address of a device is secret and addresses of pages end up in log files.</summary>
public record DeviceDto([Required, StringLength(PushSubscription.EndpointMaxLength)] string Endpoint);

[ApiController]
public class RemindersController(ReminderService reminders) : ControllerBase
{
    /// <summary>The caller's own choice. Others choose for themselves.</summary>
    [HttpGet("api/animals/{animalId:guid}/reminder")]
    public async Task<ReminderDto> Get(Guid animalId, CancellationToken cancellationToken) =>
        ReminderDto.From(await reminders.GetSettingAsync(User.ToCaller(), animalId, cancellationToken));

    [HttpPut("api/animals/{animalId:guid}/reminder")]
    public async Task<ReminderDto> Change(Guid animalId, ReminderDto dto, CancellationToken cancellationToken) =>
        ReminderDto.From(await reminders.ChangeSettingAsync(
            User.ToCaller(), animalId, dto.MinutesBefore, dto.OverdueAfterMinutes, cancellationToken));

    [HttpGet("api/push-subscriptions/key")]
    public PushKeyDto Key() => new(reminders.PublicKey);

    /// <summary>Turns notifications on for a device. Doing it again does no harm.</summary>
    [HttpPut("api/push-subscriptions")]
    public async Task<NoContentResult> SaveDevice(SaveDeviceDto dto, CancellationToken cancellationToken)
    {
        await reminders.SaveDeviceAsync(
            User.ToCaller(), new DeviceKeys(dto.Endpoint, dto.P256dh, dto.Auth), cancellationToken);
        return NoContent();
    }

    [HttpDelete("api/push-subscriptions")]
    public async Task<NoContentResult> ForgetDevice([FromBody] DeviceDto dto, CancellationToken cancellationToken)
    {
        await reminders.ForgetDeviceAsync(User.ToCaller(), dto.Endpoint, cancellationToken);
        return NoContent();
    }

    /// <summary>Sends a notification to see whether it works. Answers 502 when the push service refuses it.</summary>
    [HttpPost("api/push-subscriptions/test")]
    public async Task<IActionResult> Test(DeviceDto dto, CancellationToken cancellationToken) =>
        await reminders.SendTestAsync(User.ToCaller(), dto.Endpoint, cancellationToken)
            ? NoContent()
            : Problem("The push service did not accept the message.", statusCode: StatusCodes.Status502BadGateway);
}
