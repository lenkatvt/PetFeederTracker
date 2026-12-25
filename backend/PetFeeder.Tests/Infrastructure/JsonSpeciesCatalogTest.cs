using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Infrastructure.Content;

namespace PetFeeder.Tests.Infrastructure;

public sealed class JsonSpeciesCatalogTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("petfeeder-species-").FullName;

    private const string Cat = """
        {
          "code": "cat", "name": { "nl": "Kat", "en": "Cat" }, "lastReviewed": "2026-12-25",
          "sections": {
            "general": [], "feeding": [], "attention": [], "care": [],
            "avoid": [{ "text": { "nl": "Chocolade.", "en": "Chocolate." }, "sourceIds": ["vet"] }]
          },
          "sources": [{ "id": "vet", "title": "Cats", "publisher": "A vet", "url": "https://example.com/cats" }]
        }
        """;

    [Fact]
    public void ShouldReadEveryFile()
    {
        Write("cat", Cat);

        ISpeciesCatalog catalog = JsonSpeciesCatalog.Load(_directory);

        var cat = Assert.Single(catalog.All);
        Assert.Equal(("Kat", new DateOnly(2026, 12, 25)), (cat.Name.Nl, cat.LastReviewed));
        Assert.Equal("Chocolate.", Assert.Single(cat.Sections.Avoid).Text.En);
        Assert.Equal("A vet", Assert.Single(cat.Sources).Publisher);
        Assert.True(catalog.Contains("cat"));
        Assert.False(catalog.Contains("dog"));
    }

    [Theory]
    [InlineData("\"code\": \"cat\"", "\"code\": \"dog\"")]
    [InlineData(", \"en\": \"Cat\"", "")]
    [InlineData("\"en\": \"Cat\"", "\"en\": null")]
    [InlineData("\"en\": \"Chocolate.\"", "\"en\": \" \"")]
    [InlineData("\"nl\": \"Chocolade.\"", "\"nl\": \"\"")]
    [InlineData("\"care\": [],", "")]
    [InlineData(", \"lastReviewed\": \"2026-12-25\"", "")]
    [InlineData("[\"vet\"]", "[]")]
    [InlineData("[\"vet\"]", "[\"vet\", \"unknown\"]")]
    [InlineData("https://example.com", "http://example.com")]
    [InlineData("https://example.com", "")]
    [InlineData("\"sources\": [", "\"sources\": [{ \"id\": \"vet\", \"title\": \"B\", \"publisher\": \"B\", \"url\": \"https://b.example\" },")]
    [InlineData("{", "not json")]
    public void ShouldNameTheFileThatIsWrong(string right, string wrong)
    {
        Assert.Contains(right, Cat);
        Write("cat", Cat.Replace(right, wrong));

        var error = Assert.Throws<InvalidOperationException>(() => JsonSpeciesCatalog.Load(_directory));

        Assert.StartsWith("The species file cat.json is wrong:", error.Message);
    }

    [Fact]
    public void ShouldNotStartWithoutSpecies() =>
        Assert.Throws<InvalidOperationException>(() => JsonSpeciesCatalog.Load(_directory));

    public void Dispose() => Directory.Delete(_directory, true);

    private void Write(string name, string json) => File.WriteAllText(Path.Combine(_directory, $"{name}.json"), json);
}
