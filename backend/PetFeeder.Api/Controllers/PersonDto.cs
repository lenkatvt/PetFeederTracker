namespace PetFeeder.Api.Controllers;

/// <summary>Someone who looks after an animal.</summary>
public record PersonDto(Guid UserId, string Name)
{
    /// <summary>Null as well when that person no longer looks after the animal.</summary>
    public static PersonDto? Find(IReadOnlyDictionary<Guid, string> people, Guid? userId) =>
        userId is { } id && people.TryGetValue(id, out var name) ? new PersonDto(id, name) : null;
}
