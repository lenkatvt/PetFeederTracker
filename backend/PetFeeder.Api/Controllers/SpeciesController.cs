using Microsoft.AspNetCore.Mvc;
using PetFeeder.Api.Domain.Animals;

namespace PetFeeder.Api.Controllers;

public record LocalizedTextDto(string Nl, string En);

public record SpeciesDto(string Code, LocalizedTextDto Name);

[ApiController]
[Route("api/species")]
public class SpeciesController(ISpeciesCatalog catalog) : ControllerBase
{
    [HttpGet]
    public IEnumerable<SpeciesDto> List() =>
        catalog.All.Select(s => new SpeciesDto(s.Code, new LocalizedTextDto(s.Name.Nl, s.Name.En)));
}
