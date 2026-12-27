using ImageMagick;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>For each point of the photo, how sure the model is that it belongs to the clothes, from 0 to 255. Always Side by Side points.</summary>
public record ClothesMask(byte[] Points, byte[] Rgb)
{
    public const int Side = 320;
    public const byte Sure = 128;
}

/// <summary>Tells the clothes from the floor, bed or wall behind them. It runs on this server, so photos never leave it.</summary>
public sealed class ClothesFinder : IDisposable
{
    // What the model was trained with.
    private static readonly float[] Mean = [0.485f, 0.456f, 0.406f];
    private static readonly float[] Spread = [0.229f, 0.224f, 0.225f];

    // The model takes a few hundred megabytes while it works, so it only stays loaded as long as it's needed.
    private static readonly string Model = Path.Combine(AppContext.BaseDirectory, "Models", "u2netp.onnx");
    private readonly SemaphoreSlim _oneAtATime = new(1);

    /// <summary>Returns nothing if there is no clear piece of clothing.</summary>
    public async Task<ClothesMask?> FindAsync(string photo, CancellationToken stop)
    {
        await _oneAtATime.WaitAsync(stop);
        try
        {
            return await Task.Run(() => Find(photo), stop);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private static ClothesMask? Find(string photo)
    {
        const int side = ClothesMask.Side;
        using var image = new MagickImage(photo);
        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);
        image.Resize(new MagickGeometry(side, side) { IgnoreAspectRatio = true });
        var rgb = image.GetPixels().ToByteArray(PixelMapping.RGB)!;

        var input = new DenseTensor<float>([1, 3, side, side]);
        var values = input.Buffer.Span;
        float brightest = Math.Max(rgb.Max(), (byte)1);
        for (var i = 0; i < side * side; i++)
            for (var channel = 0; channel < 3; channel++)
                values[channel * side * side + i] = (rgb[i * 3 + channel] / brightest - Mean[channel]) / Spread[channel];

        using var options = new Microsoft.ML.OnnxRuntime.SessionOptions { IntraOpNumThreads = 2, EnableCpuMemArena = false };
        using var session = new InferenceSession(Model, options);
        using var answer = session.Run([NamedOnnxValue.CreateFromTensor(session.InputNames[0], input)]);
        var sure = answer[0].AsEnumerable<float>().Take(side * side).ToArray();

        float lowest = sure.Min(), highest = sure.Max();
        if (highest < 0.5f) return null;
        var points = sure.Select(value => (byte)(255 * (value - lowest) / Math.Max(highest - lowest, 1e-6f))).ToArray();
        // Less than one in fifty isn't a photo of clothes.
        return points.Count(point => point >= ClothesMask.Sure) < side * side / 50 ? null : new ClothesMask(points, rgb);
    }

    public void Dispose() => _oneAtATime.Dispose();
}
