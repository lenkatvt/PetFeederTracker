using PetFeeder.Api.Domain;
using PetFeeder.Api.Domain.Animals;
using PetFeeder.Api.Domain.Groups;
using PetFeeder.Api.Domain.Users;

namespace PetFeeder.Api.Services;

public record SaveAnimalCommand(AnimalDetails Details, int? WeightGrams);

public class AnimalService(
    ProfileService profiles, IAnimalRepository animals, IGroupRepository groups, ISpeciesCatalog species,
    IPhotoStore photos, TimeProvider time)
{
    public async Task<IReadOnlyList<VisibleAnimal>> ListAsync(
        CallerIdentity caller, CancellationToken cancellationToken)
    {
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        return await animals.ListVisibleAsync(user.Id, cancellationToken);
    }

    public async Task<VisibleAnimal> GetAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken) =>
        await FindAsync(await profiles.GetOrRegisterAsync(caller, cancellationToken), id, cancellationToken);

    public async Task<VisibleAnimal> AddAsync(
        CallerIdentity caller, SaveAnimalCommand command, CancellationToken cancellationToken)
    {
        RequireKnownSpecies(command);
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var today = TodayFor(user);

        var animal = Animal.Create(user.Id, command.Details, today);
        if (command.WeightGrams is { } grams) animal.RecordWeight(grams, today, today);
        animals.Add(animal);
        await animals.SaveChangesAsync(cancellationToken);
        return new VisibleAnimal(animal, user.Id, null);
    }

    public async Task<VisibleAnimal> ChangeAsync(
        CallerIdentity caller, Guid id, SaveAnimalCommand command, CancellationToken cancellationToken)
    {
        RequireKnownSpecies(command);
        var user = await profiles.GetOrRegisterAsync(caller, cancellationToken);
        var visible = await FindAsync(user, id, cancellationToken);
        visible.RequireEdit();
        var today = TodayFor(user);

        var animal = visible.Animal;
        animal.ChangeDetails(command.Details, today);
        if (command.WeightGrams is { } grams && grams != animal.CurrentWeight?.Grams)
            animal.RecordWeight(grams, today, today);
        await animals.SaveChangesAsync(cancellationToken);
        return visible;
    }

    /// <summary>Shares the animal with one group, or makes it private again when the group is null.</summary>
    public async Task<VisibleAnimal> ShareAsync(
        CallerIdentity caller, Guid id, Guid? groupId, CancellationToken cancellationToken)
    {
        var visible = await GetAsync(caller, id, cancellationToken);
        visible.RequireMine();

        GroupRole? role = null;
        if (groupId is { } chosen)
        {
            role = VisibleGroup.Of(await groups.FindAsync(chosen, cancellationToken), visible.UserId).Role;
            visible.Animal.ShareWith(chosen);
        }
        else
        {
            visible.Animal.MakePrivate();
        }

        await animals.SaveChangesAsync(cancellationToken);
        return visible with { Role = role };
    }

    public async Task DeleteAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken)
    {
        var visible = await GetAsync(caller, id, cancellationToken);
        visible.RequireMine();
        animals.Remove(visible.Animal);
        await animals.SaveChangesAsync(cancellationToken);
        DeleteFile(visible.Animal.PhotoId);
    }

    public async Task<Stream> OpenPhotoAsync(CallerIdentity caller, Guid id, CancellationToken cancellationToken)
    {
        var visible = await GetAsync(caller, id, cancellationToken);
        return (visible.Animal.PhotoId is { } photoId ? photos.Open(photoId) : null)
            ?? throw new NotFoundException("This animal has no photo.");
    }

    public async Task<VisibleAnimal> ChangePhotoAsync(
        CallerIdentity caller, Guid id, byte[] jpeg, CancellationToken cancellationToken)
    {
        var visible = await GetAsync(caller, id, cancellationToken);
        visible.RequireEdit();
        return await UsePhotoAsync(visible, await photos.SaveAsync(jpeg, cancellationToken), cancellationToken);
    }

    public async Task<VisibleAnimal> RemovePhotoAsync(
        CallerIdentity caller, Guid id, CancellationToken cancellationToken)
    {
        var visible = await GetAsync(caller, id, cancellationToken);
        visible.RequireEdit();
        return await UsePhotoAsync(visible, null, cancellationToken);
    }

    // The old file goes last: when saving fails, the animal still has its photo.
    private async Task<VisibleAnimal> UsePhotoAsync(
        VisibleAnimal visible, Guid? photoId, CancellationToken cancellationToken)
    {
        var previous = visible.Animal.ChangePhoto(photoId);
        await animals.SaveChangesAsync(cancellationToken);
        DeleteFile(previous);
        return visible;
    }

    private void DeleteFile(Guid? photoId)
    {
        if (photoId is { } id) photos.Delete(id);
    }

    private async Task<VisibleAnimal> FindAsync(UserProfile user, Guid id, CancellationToken cancellationToken) =>
        await animals.FindVisibleAsync(id, user.Id, cancellationToken)
        ?? throw new NotFoundException("This animal does not exist.");

    private void RequireKnownSpecies(SaveAnimalCommand command)
    {
        if (!species.Contains(command.Details.SpeciesCode)) throw new DomainRuleException("The species is unknown.");
    }

    private DateOnly TodayFor(UserProfile user) => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(time.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(user.TimeZone)).DateTime);
}
