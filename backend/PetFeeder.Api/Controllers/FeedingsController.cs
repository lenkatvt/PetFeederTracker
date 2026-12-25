using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Feeding;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record DayMomentDto(
    Guid MomentId, TimeOnly Time, string FoodType, decimal Amount, FoodUnit Unit, string? Notes, decimal Given,
    FeedingStatus Status);

/// <param name="Status">Null when nothing is planned.</param>
/// <param name="Next">The first planned time after this day. Null when the animal has no schedule.</param>
public record FeedingDayDto(
    Guid AnimalId, DateOnly Date, FeedingStatus? Status, IReadOnlyList<DayMomentDto> Moments, PlannedTime? Next)
{
    public static FeedingDayDto From(Guid animalId, FeedingDay day) => new(
        animalId,
        day.Date,
        day.Status,
        day.Moments
            .Select(m => new DayMomentDto(
                m.Moment.Id, m.Moment.Time, m.Moment.Portion.FoodType, m.Moment.Portion.Amount, m.Moment.Portion.Unit,
                m.Moment.Notes, m.Given, m.Status))
            .ToList(),
        day.Next);
}

public record FeedingDto(
    Guid Id, Guid AnimalId, FeedingKind Kind, string FoodType, decimal Amount, FoodUnit Unit, DateTime FedAt, string? Notes,
    string? ByName, bool ByMe, bool CanUndo)
{
    public static FeedingDto From(SeenFeeding seen) => new(
        seen.Feeding.Id, seen.Feeding.AnimalId, seen.Feeding.Kind, seen.Feeding.Portion.FoodType,
        seen.Feeding.Portion.Amount, seen.Feeding.Portion.Unit, seen.Feeding.FedAt, seen.Feeding.Notes, seen.ByName, seen.ByMe, seen.CanUndo);
}

public record FeedingPageDto(IReadOnlyList<FeedingDto> Feedings, bool HasMore);

/// <param name="MomentId">With PlannedDate: the planned moment a meal counts for. Leave both out for anything else.</param>
public record RegisterFeedingDto(
    [Required] Guid? Id,
    [Required] FeedingKind? Kind,
    Guid? MomentId,
    DateOnly? PlannedDate,
    [Required, StringLength(Portion.FoodTypeMaxLength)] string FoodType,
    [Required] decimal? Amount,
    [Required] FoodUnit? Unit,
    [Required] DateTimeOffset? FedAt,
    [StringLength(FeedingSchedule.NotesMaxLength)] string? Notes,
    bool Confirmed = false)
{
    public RegisterFeedingCommand ToCommand() => new(
        Id!.Value, Kind!.Value, Planned(), new Portion(FoodType, Amount!.Value, Unit!.Value), FedAt!.Value.UtcDateTime,
        Notes, Confirmed);

    private PlannedFeeding? Planned() => (MomentId, PlannedDate) switch
    {
        ({ } momentId, { } date) => new PlannedFeeding(momentId, date),
        (null, null) => null,
        _ => throw new DomainRuleException("A planned feeding needs both a moment and a date.")
    };
}

[ApiController]
public class FeedingsController(FeedingService feedings) : ControllerBase
{
    /// <summary>What every animal should get and already got, today or on the given date.</summary>
    [HttpGet("api/feeding-days")]
    public async Task<IEnumerable<FeedingDayDto>> Days(DateOnly? date, CancellationToken cancellationToken) =>
        (await feedings.ListDaysAsync(User.ToCaller(), date, cancellationToken))
            .Select(d => FeedingDayDto.From(d.Key, d.Value));

    /// <summary>The last few feedings of all animals.</summary>
    [HttpGet("api/feedings/recent")]
    public async Task<IEnumerable<FeedingDto>> Recent(CancellationToken cancellationToken) =>
        (await feedings.ListRecentAsync(User.ToCaller(), cancellationToken)).Select(FeedingDto.From);

    [HttpGet("api/animals/{animalId:guid}/feedings")]
    public async Task<FeedingPageDto> List(
        Guid animalId, CancellationToken cancellationToken, [Range(0, 100_000)] int page = 0)
    {
        var (found, hasMore) = await feedings.ListAsync(User.ToCaller(), animalId, page, cancellationToken);
        return new FeedingPageDto(found.Select(FeedingDto.From).ToList(), hasMore);
    }

    /// <summary>Answers 409 with the previous meal when the animal probably ate already and Confirmed is false.</summary>
    [HttpPost("api/animals/{animalId:guid}/feedings")]
    public async Task<ActionResult<FeedingDto>> Register(
        Guid animalId, RegisterFeedingDto dto, CancellationToken cancellationToken)
    {
        try
        {
            return FeedingDto.From(
                await feedings.RegisterAsync(User.ToCaller(), animalId, dto.ToCommand(), cancellationToken));
        }
        catch (DoubleFeedingException warning)
        {
            return Problem(
                warning.Message,
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>
                {
                    ["previous"] = FeedingDto.From(warning.Previous),
                    ["momentCompleted"] = warning.MomentCompleted
                });
        }
    }

    [HttpDelete("api/feedings/{id:guid}")]
    public async Task<IActionResult> Undo(Guid id, CancellationToken cancellationToken)
    {
        await feedings.UndoAsync(User.ToCaller(), id, cancellationToken);
        return NoContent();
    }
}
