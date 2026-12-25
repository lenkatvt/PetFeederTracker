namespace PetFeeder.Api.Domain.Animals;

public interface IPhotoStore
{
    /// <summary>Stores a JPEG without its metadata, such as the place where it was taken.</summary>
    Task<Guid> SaveAsync(byte[] jpeg, CancellationToken cancellationToken);

    Stream? Open(Guid photoId);

    void Delete(Guid photoId);
}
