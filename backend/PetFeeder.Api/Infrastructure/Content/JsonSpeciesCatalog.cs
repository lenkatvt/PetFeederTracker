using System.Text.Json;
using PetFeeder.Api.Domain.Animals;

namespace PetFeeder.Api.Infrastructure.Content;

/// <summary>Reads one JSON file per species. A new species is only a new file.</summary>
public class JsonSpeciesCatalog : ISpeciesCatalog
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    private readonly Dictionary<string, Species> _species;

    private JsonSpeciesCatalog(Dictionary<string, Species> species) => _species = species;

    public IReadOnlyCollection<Species> All => _species.Values;

    public Species? Find(string code) => _species.GetValueOrDefault(code);

    /// <summary>Stops the start of the API when a file is incomplete, so mistakes are found at once.</summary>
    public static JsonSpeciesCatalog Load(string directory)
    {
        var species = Directory.EnumerateFiles(directory, "*.json").Order().Select(Read).ToList();
        if (species.Count == 0) throw new InvalidOperationException($"No species found in {directory}.");
        return new JsonSpeciesCatalog(species.ToDictionary(s => s.Code));
    }

    private static Species Read(string file)
    {
        try
        {
            var species = JsonSerializer.Deserialize<Species>(File.ReadAllText(file), Options)
                ?? throw new JsonException("The file is empty.");
            if (species.Code != Path.GetFileNameWithoutExtension(file))
                throw new JsonException("The code must be the same as the file name.");
            Check(species);
            return species;
        }
        catch (JsonException e)
        {
            throw new InvalidOperationException($"The species file {Path.GetFileName(file)} is wrong: {e.Message}", e);
        }
    }

    /// <summary>Advice about animals must be complete in both languages, and must say where it comes from.</summary>
    private static void Check(Species species)
    {
        if (species.Sources.FirstOrDefault(s => !s.Url.IsAbsoluteUri || s.Url.Scheme != Uri.UriSchemeHttps) is { } unsafeSource)
            throw new JsonException($"The source {unsafeSource.Id} needs an https address.");
        if (species.Sources.GroupBy(s => s.Id).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw new JsonException($"The source {twice.Key} is there twice.");

        var sourceIds = species.Sources.Select(s => s.Id).ToHashSet();
        foreach (var advice in species.Sections.All())
        {
            if (string.IsNullOrWhiteSpace(advice.Text.Nl) || string.IsNullOrWhiteSpace(advice.Text.En))
                throw new JsonException($"A text is missing next to \"{advice.Text.Nl}{advice.Text.En}\".");
            if (advice.SourceIds.Count == 0 || !sourceIds.IsSupersetOf(advice.SourceIds))
                throw new JsonException($"The source is missing for \"{advice.Text.Nl}\".");
        }
    }
}
