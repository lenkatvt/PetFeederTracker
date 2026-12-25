using PetFeeder.Api.Domain.Animals;

namespace PetFeeder.Api.Infrastructure.Photos;

public class FilePhotoStore : IPhotoStore
{
    private readonly string _directory;

    public FilePhotoStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public async Task<Guid> SaveAsync(byte[] jpeg, CancellationToken cancellationToken)
    {
        var photoId = Guid.CreateVersion7();
        await File.WriteAllBytesAsync(PathOf(photoId), JpegMetadata.Remove(jpeg), cancellationToken);
        return photoId;
    }

    public Stream? Open(Guid photoId) => File.Exists(PathOf(photoId)) ? File.OpenRead(PathOf(photoId)) : null;

    public void Delete(Guid photoId) => File.Delete(PathOf(photoId));

    private string PathOf(Guid photoId) => Path.Combine(_directory, $"{photoId:N}.jpg");
}
