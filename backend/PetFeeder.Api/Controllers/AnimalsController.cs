using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Services;

namespace PetFeeder.Api.Controllers;

public record AnimalDto(
    Guid Id, string Name, string SpeciesCode, DateOnly? BirthDate, Sex Sex, string? Colors, string? Breed,
    string? Notes, string? MedicalNotes, int? WeightGrams, DateOnly? WeighedOn, Guid? PhotoId,
    Guid? GroupId, bool CanEdit, bool CanDelete)
{
    public static AnimalDto From(VisibleAnimal visible)
    {
        var animal = visible.Animal;
        return new AnimalDto(
            animal.Id, animal.Name, animal.SpeciesCode, animal.BirthDate, animal.Sex, animal.Colors, animal.Breed,
            animal.Notes, animal.MedicalNotes, animal.CurrentWeight?.Grams, animal.CurrentWeight?.MeasuredOn,
            animal.PhotoId, animal.GroupId, visible.CanEdit, visible.IsMine);
    }
}

/// <param name="WeightGrams">A new measurement of today when it differs from the last one. Empty changes nothing.</param>
public record SaveAnimalDto(
    [Required, StringLength(Animal.NameMaxLength)] string Name,
    [Required] string SpeciesCode,
    DateOnly? BirthDate,
    [Required] Sex? Sex,
    [StringLength(Animal.ShortTextMaxLength)] string? Colors,
    [StringLength(Animal.ShortTextMaxLength)] string? Breed,
    [StringLength(Animal.NotesMaxLength)] string? Notes,
    [StringLength(Animal.NotesMaxLength)] string? MedicalNotes,
    int? WeightGrams)
{
    public SaveAnimalCommand ToCommand() => new(
        new AnimalDetails(Name, SpeciesCode, BirthDate, Sex!.Value, Colors, Breed, Notes, MedicalNotes), WeightGrams);
}

/// <param name="GroupId">Null makes the animal private.</param>
public record ShareAnimalDto(Guid? GroupId);

[ApiController]
[Route("api/animals")]
public class AnimalsController(AnimalService animals) : ControllerBase
{
    private const int MaxPhotoBytes = 2 * 1024 * 1024;

    [HttpGet]
    public async Task<IEnumerable<AnimalDto>> List(CancellationToken cancellationToken) =>
        (await animals.ListAsync(User.ToCaller(), cancellationToken)).Select(AnimalDto.From);

    [HttpGet("{id:guid}")]
    public async Task<AnimalDto> Get(Guid id, CancellationToken cancellationToken) =>
        AnimalDto.From(await animals.GetAsync(User.ToCaller(), id, cancellationToken));

    [HttpPost]
    public async Task<CreatedAtActionResult> Add(SaveAnimalDto dto, CancellationToken cancellationToken)
    {
        var added = AnimalDto.From(await animals.AddAsync(User.ToCaller(), dto.ToCommand(), cancellationToken));
        return CreatedAtAction(nameof(Get), new { id = added.Id }, added);
    }

    [HttpPut("{id:guid}")]
    public async Task<AnimalDto> Change(Guid id, SaveAnimalDto dto, CancellationToken cancellationToken) =>
        AnimalDto.From(await animals.ChangeAsync(User.ToCaller(), id, dto.ToCommand(), cancellationToken));

    [HttpPut("{id:guid}/group")]
    public async Task<AnimalDto> Share(Guid id, ShareAnimalDto dto, CancellationToken cancellationToken) =>
        AnimalDto.From(await animals.ShareAsync(User.ToCaller(), id, dto.GroupId, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<NoContentResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await animals.DeleteAsync(User.ToCaller(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/photo")]
    public async Task<FileStreamResult> GetPhoto(Guid id, CancellationToken cancellationToken) =>
        File(await animals.OpenPhotoAsync(User.ToCaller(), id, cancellationToken), "image/jpeg");

    /// <summary>The body is the JPEG itself. The app makes it small before sending it.</summary>
    [HttpPut("{id:guid}/photo")]
    [Consumes("image/jpeg")]
    [RequestSizeLimit(MaxPhotoBytes)]
    public async Task<AnimalDto> ChangePhoto(Guid id, CancellationToken cancellationToken)
    {
        using var jpeg = new MemoryStream();
        await Request.Body.CopyToAsync(jpeg, cancellationToken);
        return AnimalDto.From(
            await animals.ChangePhotoAsync(User.ToCaller(), id, jpeg.ToArray(), cancellationToken));
    }

    [HttpDelete("{id:guid}/photo")]
    public async Task<AnimalDto> RemovePhoto(Guid id, CancellationToken cancellationToken) =>
        AnimalDto.From(await animals.RemovePhotoAsync(User.ToCaller(), id, cancellationToken));
}
