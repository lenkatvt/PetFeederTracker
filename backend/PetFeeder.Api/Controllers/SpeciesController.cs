using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;

namespace PetFeeder.Api.Controllers;

public record LocalizedTextDto(string Nl, string En)
{
    public static LocalizedTextDto From(LocalizedText text) => new(text.Nl, text.En);
}

public record SpeciesDto(string Code, LocalizedTextDto Name);

public record AdviceDto(LocalizedTextDto Text, IReadOnlyList<string> SourceIds);

public record SpeciesSectionsDto(
    IEnumerable<AdviceDto> General, IEnumerable<AdviceDto> Feeding, IEnumerable<AdviceDto> Avoid,
    IEnumerable<AdviceDto> Attention, IEnumerable<AdviceDto> Care)
{
    public static SpeciesSectionsDto From(SpeciesSections sections) => new(
        From(sections.General), From(sections.Feeding), From(sections.Avoid),
        From(sections.Attention), From(sections.Care));

    private static IEnumerable<AdviceDto> From(IEnumerable<Advice> advice) =>
        advice.Select(a => new AdviceDto(LocalizedTextDto.From(a.Text), a.SourceIds));
}

public record SourceDto(string Id, string Title, string Publisher, Uri Url);

public record SpeciesInfoDto(
    string Code, LocalizedTextDto Name, DateOnly LastReviewed, SpeciesSectionsDto Sections,
    IEnumerable<SourceDto> Sources);

[ApiController]
[Route("api/species")]
public class SpeciesController(ISpeciesCatalog catalog) : ControllerBase
{
    [HttpGet]
    public IEnumerable<SpeciesDto> List() =>
        catalog.All.Select(s => new SpeciesDto(s.Code, LocalizedTextDto.From(s.Name)));

    [HttpGet("{code}")]
    public SpeciesInfoDto Get(string code)
    {
        var species = catalog.Find(code) ?? throw new NotFoundException("This species does not exist.");
        return new SpeciesInfoDto(
            species.Code, LocalizedTextDto.From(species.Name), species.LastReviewed,
            SpeciesSectionsDto.From(species.Sections),
            species.Sources.Select(s => new SourceDto(s.Id, s.Title, s.Publisher, s.Url)));
    }
}
