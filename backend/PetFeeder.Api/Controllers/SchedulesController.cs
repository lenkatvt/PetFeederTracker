using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record FeedingMomentDto(
    Guid Id, IReadOnlyList<DayOfWeek> Days, TimeOnly Time, string FoodType, decimal Amount, FoodUnit Unit,
    string? Notes);

/// <param name="Moments">By time. Empty when the animal has no schedule.</param>
public record ScheduleDto(Guid AnimalId, IReadOnlyList<FeedingMomentDto> Moments)
{
    public static ScheduleDto From(Guid animalId, FeedingSchedule? schedule) => new(
        animalId,
        (schedule?.Moments ?? [])
            .OrderBy(m => m.Time)
            .Select(m => new FeedingMomentDto(
                m.Id, m.Days.ToDays(), m.Time, m.Portion.FoodType, m.Portion.Amount, m.Portion.Unit, m.Notes))
            .ToList());
}

public record SaveFeedingMomentDto(
    [Required] IReadOnlyList<DayOfWeek> Days,
    [Required] TimeOnly? Time,
    [Required, StringLength(Portion.FoodTypeMaxLength)] string FoodType,
    [Required] decimal? Amount,
    [Required] FoodUnit? Unit,
    [StringLength(FeedingSchedule.NotesMaxLength)] string? Notes)
{
    public FeedingMomentDetails ToDetails() =>
        new(Days.ToWeekdays(), Time!.Value, new Portion(FoodType, Amount!.Value, Unit!.Value), Notes);
}

public record SaveScheduleDto([Required] IReadOnlyList<SaveFeedingMomentDto> Moments);

[ApiController]
public class SchedulesController(ScheduleService schedules) : ControllerBase
{
    /// <summary>Only the animals that have a schedule.</summary>
    [HttpGet("api/schedules")]
    public async Task<IEnumerable<ScheduleDto>> List(CancellationToken cancellationToken) =>
        (await schedules.ListAsync(User.ToCaller(), cancellationToken)).Select(s => ScheduleDto.From(s.AnimalId, s));

    [HttpGet("api/animals/{animalId:guid}/schedule")]
    public async Task<ScheduleDto> Get(Guid animalId, CancellationToken cancellationToken) =>
        ScheduleDto.From(animalId, await schedules.GetAsync(User.ToCaller(), animalId, cancellationToken));

    [HttpPut("api/animals/{animalId:guid}/schedule")]
    public async Task<ScheduleDto> Replace(
        Guid animalId, SaveScheduleDto dto, CancellationToken cancellationToken)
    {
        var moments = dto.Moments.Select(m => m.ToDetails()).ToList();
        return ScheduleDto.From(
            animalId, await schedules.ReplaceAsync(User.ToCaller(), animalId, moments, cancellationToken));
    }
}
