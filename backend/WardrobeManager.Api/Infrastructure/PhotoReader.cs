using ImageMagick;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Infrastructure;

public class NotAPhotoException(string message) : Exception(message);

public record PhotoDetails(PhotoFormat Format, int Width, int Height);

/// <summary>Opens uploaded photos and makes the small versions.</summary>
public sealed class PhotoReader
{
    public const long MaxPixels = 100_000_000;
    private const uint SmallSide = 400;
    private const uint LargeSide = 1600;

    // A big photo takes hundreds of megabytes while it's open.
    private readonly SemaphoreSlim _oneAtATime = new(1);

    static PhotoReader()
    {
        ResourceLimits.Memory = 768_000_000;
        ResourceLimits.Thread = 2;
    }

    /// <summary>Checks the original and writes the small versions next to it.</summary>
    public async Task<PhotoDetails> ReadAsync(PhotoFolder folder, CancellationToken stop)
    {
        var format = await FindFormatAsync(folder.Original, stop)
            ?? throw new NotAPhotoException("This isn't a photo we can read. Use a JPEG, PNG or HEIC file.");

        await _oneAtATime.WaitAsync(stop);
        try
        {
            return await Task.Run(() => Read(folder, format), stop);
        }
        catch (MagickException)
        {
            throw new NotAPhotoException("This photo is damaged and can't be opened.");
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private static PhotoDetails Read(PhotoFolder folder, PhotoFormat format)
    {
        // Naming the format keeps ImageMagick from trying its many other ones.
        var settings = new MagickReadSettings
        {
            Format = format switch
            {
                PhotoFormat.Jpeg => MagickFormat.Jpeg,
                PhotoFormat.Png => MagickFormat.Png,
                _ => MagickFormat.Heic,
            },
        };

        using var image = new MagickImage();
        image.Ping(folder.Original, settings);
        if ((long)image.Width * image.Height > MaxPixels)
            throw new NotAPhotoException($"This photo is too large. The most is {MaxPixels / 1_000_000} megapixels.");

        var isOnItsSide = image.Orientation is Orientation.LeftTop or Orientation.RightTop or Orientation.RightBottom or Orientation.LeftBottom;
        var (width, height) = isOnItsSide ? (image.Height, image.Width) : (image.Width, image.Height);

        // Lets the JPEG reader skip detail that the versions don't need. It would enlarge a photo below this size.
        if (Math.Max(width, height) > LargeSide * 2) settings.SetDefine(MagickFormat.Jpeg, "size", $"{LargeSide * 2}x{LargeSide * 2}");
        image.Read(folder.Original, settings);
        image.AutoOrient();
        if (image.GetColorProfile() is not null) image.TransformColorSpace(ColorProfiles.SRGB);
        else if (image.ColorSpace == ColorSpace.CMYK) image.ColorSpace = ColorSpace.sRGB;
        image.Strip();
        image.Quality = 82;

        Shrink(image, LargeSide, folder.Large);
        Shrink(image, SmallSide, folder.Small);
        return new PhotoDetails(format, (int)width, (int)height);
    }

    private static void Shrink(MagickImage image, uint side, string file)
    {
        image.Resize(new MagickGeometry(side, side) { Greater = true });
        image.Write(file, MagickFormat.WebP);
    }

    private static async Task<PhotoFormat?> FindFormatAsync(string file, CancellationToken stop)
    {
        var start = new byte[12];
        await using var stream = File.OpenRead(file);
        await stream.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, stop);

        ReadOnlySpan<byte> bytes = start;
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return PhotoFormat.Jpeg;
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return PhotoFormat.Png;
        var isHeic = bytes[4..8].SequenceEqual("ftyp"u8)
            && (bytes[8..11].SequenceEqual("hei"u8) || bytes[8..11].SequenceEqual("hev"u8) || bytes[8..12].SequenceEqual("mif1"u8));
        return isHeic ? PhotoFormat.Heic : null;
    }
}
