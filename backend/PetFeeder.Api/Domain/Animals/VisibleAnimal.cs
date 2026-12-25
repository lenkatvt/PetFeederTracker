using PetFeeder.Api.Domain.Groups;

namespace PetFeeder.Api.Domain.Animals;

/// <summary>An animal together with what one user may do with it.</summary>
/// <param name="Role">The role of the user in the group of the animal, or null when it is private.</param>
public record VisibleAnimal(Animal Animal, Guid UserId, GroupRole? Role)
{
    public bool IsMine => Animal.OwnerId == UserId;

    public bool CanEdit => IsMine || Role is GroupRole.Manager or GroupRole.Owner;

    public void RequireEdit()
    {
        if (!CanEdit) throw new NotAllowedException("You may not change this animal.");
    }

    public void RequireMine()
    {
        if (!IsMine) throw new NotAllowedException("Only the owner may do this.");
    }
}
