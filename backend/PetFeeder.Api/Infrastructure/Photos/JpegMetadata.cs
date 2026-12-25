using PetFeeder.Api.Domain;

namespace PetFeeder.Api.Infrastructure.Photos;

/// <summary>
/// Copies only the image itself out of a JPEG. Location, camera and comments sit in separate
/// segments (APP1 to APP15 and COM), and some phones add extra data after the end of the image.
/// </summary>
public static class JpegMetadata
{
    private const byte Start = 0xD8, End = 0xD9, StartOfScan = 0xDA, Comment = 0xFE;

    public static byte[] Remove(byte[] jpeg)
    {
        if (jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != Start) throw Invalid();

        using var clean = new MemoryStream(jpeg.Length);
        clean.Write([0xFF, Start]);
        var hasImage = false;
        var position = 2;

        while (position + 2 <= jpeg.Length)
        {
            if (jpeg[position] != 0xFF) throw Invalid();
            var marker = jpeg[position + 1];
            if (marker == 0xFF)
            {
                position++; // padding
                continue;
            }

            if (marker == End)
            {
                if (!hasImage) throw Invalid();
                clean.Write([0xFF, End]);
                return clean.ToArray();
            }

            if (position + 4 > jpeg.Length) throw Invalid();
            var length = (jpeg[position + 2] << 8) | jpeg[position + 3];
            var next = position + 2 + length;
            if (length < 2 || next > jpeg.Length) throw Invalid();

            if (marker == StartOfScan)
            {
                hasImage = true;
                next = EndOfScan(jpeg, next);
            }

            if (marker is not (>= 0xE1 and <= 0xEF) and not Comment) clean.Write(jpeg, position, next - position);
            position = next;
        }

        throw Invalid();
    }

    /// <summary>In image data, FF 00 is a plain FF, and FF D0 to D7 are restart markers. Any other marker ends it.</summary>
    private static int EndOfScan(byte[] jpeg, int position)
    {
        while (position + 1 < jpeg.Length)
        {
            if (jpeg[position] == 0xFF && jpeg[position + 1] is not (0x00 or (>= 0xD0 and <= 0xD7))) return position;
            position++;
        }

        throw Invalid();
    }

    private static DomainRuleException Invalid() => new("The photo is not a valid JPEG.");
}
