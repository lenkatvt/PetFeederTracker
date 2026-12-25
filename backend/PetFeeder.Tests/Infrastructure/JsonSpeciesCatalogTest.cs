using PetFeeder.Api.Infrastructure.Content;

namespace PetFeeder.Tests.Infrastructure;

public sealed class JsonSpeciesCatalogTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("petfeeder-species-").FullName;

    [Fact]
    public void ShouldReadEveryFile()
    {
        Write("cat", """{ "code": "cat", "name": { "nl": "Kat", "en": "Cat" } }""");

        var catalog = JsonSpeciesCatalog.Load(_directory);

        Assert.Equal("Kat", Assert.Single(catalog.All).Name.Nl);
        Assert.True(catalog.Contains("cat"));
        Assert.False(catalog.Contains("dog"));
    }

    [Theory]
    [InlineData("""{ "code": "cat", "name": { "nl": "Kat" } }""")]
    [InlineData("""{ "code": "cat", "name": { "nl": "Kat", "en": null } }""")]
    [InlineData("""{ "code": "dog", "name": { "nl": "Kat", "en": "Cat" } }""")]
    [InlineData("not json")]
    public void ShouldNameTheFileThatIsWrong(string json)
    {
        Write("cat", json);

        var error = Assert.Throws<InvalidOperationException>(() => JsonSpeciesCatalog.Load(_directory));

        Assert.StartsWith("The species file cat.json is wrong:", error.Message);
    }

    [Fact]
    public void ShouldNotStartWithoutSpecies() =>
        Assert.Throws<InvalidOperationException>(() => JsonSpeciesCatalog.Load(_directory));

    public void Dispose() => Directory.Delete(_directory, true);

    private void Write(string name, string json) => File.WriteAllText(Path.Combine(_directory, $"{name}.json"), json);
}
