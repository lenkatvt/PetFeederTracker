using System.Text;
using PetFeeder.Api.Domain;
using PetFeeder.Api.Infrastructure.Photos;

namespace PetFeeder.Tests.Infrastructure;

public class JpegMetadataTest
{
    [Fact]
    public void ShouldRemoveEverythingExceptTheImage()
    {
        var clean = JpegMetadata.Remove(TestJpeg.WithLocation());

        Assert.Equal(TestJpeg.Clean(), clean);
        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(clean));
    }

    [Fact]
    public void ShouldKeepACleanPhotoAsItIs() => Assert.Equal(TestJpeg.Clean(), JpegMetadata.Remove(TestJpeg.Clean()));

    public static TheoryData<byte[]> Broken => new()
    {
        Array.Empty<byte>(),
        "<svg onload=alert(1)>"u8.ToArray(),
        new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 },
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF, 0x00 },
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x00, 0xFF, 0xD9 },
        new byte[] { 0xFF, 0xD8, 0x00, 0x00, 0x00, 0x00 },
        TestJpeg.Clean()[..^2]
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void ShouldRefuseAnythingElse(byte[] file)
    {
        var error = Assert.Throws<DomainRuleException>(() => JpegMetadata.Remove(file));

        Assert.Equal("The photo is not a valid JPEG.", error.Message);
    }
}

/// <summary>The structure of a JPEG, with two scans as in a progressive photo.</summary>
public static class TestJpeg
{
    private static readonly byte[] Start = [0xFF, 0xD8];
    private static readonly byte[] Jfif = Segment(0xE0, "JFIF"u8);
    private static readonly byte[] Table = Segment(0xDB, [1, 2, 3]);
    private static readonly byte[] Scan = [.. Segment(0xDA, [1]), 0x12, 0xFF, 0x00, 0x34, 0xFF, 0xD0, 0x56];
    private static readonly byte[] End = [0xFF, 0xD9];

    public static byte[] Clean() => [.. Start, .. Jfif, .. Table, .. Scan, .. Table, .. Scan, .. End];

    public static byte[] WithLocation() =>
    [
        .. Start, .. Jfif, .. Segment(0xE1, "Exif GPS"u8), 0xFF, .. Table, .. Segment(0xFE, "GPS"u8), .. Scan,
        .. Segment(0xEF, "GPS"u8), .. Table, .. Scan, .. End, .. "GPS after the end"u8
    ];

    private static byte[] Segment(byte marker, ReadOnlySpan<byte> data) =>
        [0xFF, marker, 0, (byte)(data.Length + 2), .. data];
}
