using ImageMagick;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Backgrounds;

/// <summary>Cuts the clothes out of photos, one after another, while the server runs. The list of waiting photos is in the database, so a restart loses nothing.</summary>
public sealed class BackgroundRemover(IServiceScopeFactory scopes, PhotoStore store, ClothesFinder finder, ILogger<BackgroundRemover> logger) : BackgroundService
{
    private readonly SemaphoreSlim _news = new(0);

    /// <summary>Call this after a photo starts waiting.</summary>
    public void Wake() => _news.Release();

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                while (await RemoveNextAsync(stop)) { }
                await _news.WaitAsync(stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
            // Such as a database that is busy for too long. The photo keeps waiting.
            catch (Exception problem)
            {
                logger.LogError(problem, "Removing backgrounds stopped. It continues in a minute");
                await Task.Delay(TimeSpan.FromMinutes(1), stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    /// <summary>Returns false when no photo is waiting.</summary>
    private async Task<bool> RemoveNextAsync(CancellationToken stop)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var id = await db.ItemPhotos.Where(p => p.Background == BackgroundRemovalStatus.Pending).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
            .Select(p => (Guid?)p.Id).FirstOrDefaultAsync(stop);
        if (id is null) return false;

        var files = store.Find(id.Value);
        var status = BackgroundRemovalStatus.Failed;
        try
        {
            if (await finder.FindAsync(files.Large, stop) is { } mask)
            {
                await Task.Run(() => CutOut(files, mask), stop);
                status = BackgroundRemovalStatus.Done;
            }
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            logger.LogWarning(problem, "The background of photo {Photo} couldn't be removed", id);
        }

        // The user can change their mind, or delete the photo, while this runs.
        var isStillWanted = await db.ItemPhotos.Where(p => p.Id == id && p.Background == BackgroundRemovalStatus.Pending)
            .ExecuteUpdateAsync(p => p.SetProperty(x => x.Background, status), stop) > 0;
        if (!isStillWanted) files.DeleteCutOut();
        return true;
    }

    private static void CutOut(PhotoFolder files, ClothesMask mask)
    {
        // The large version is enough for any screen, and takes far less memory than the original.
        using var image = new MagickImage(files.Large);
        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);

        using var alpha = new MagickImage(mask.Points, new PixelReadSettings(ClothesMask.Side, ClothesMask.Side, StorageType.Char, "R"));
        alpha.Resize(new MagickGeometry(image.Width, image.Height) { IgnoreAspectRatio = true });
        // Drops the faint haze around the clothes, and keeps the edge itself soft.
        alpha.Level(new Percentage(25), new Percentage(75));
        image.Alpha(AlphaAction.On);
        image.Composite(alpha, CompositeOperator.CopyAlpha);

        // Without the empty space around them, all clothes show at a similar size in an outfit.
        image.BackgroundColor = MagickColors.Transparent;
        image.Trim();
        image.ResetPage();
        image.Quality = 82;
        Save(image, 1600, files.LargeCutOut);
        Save(image, 400, files.SmallCutOut);
    }

    private static void Save(MagickImage image, uint side, string file)
    {
        image.Resize(new MagickGeometry(side, side) { Greater = true });
        // Moving it into place in one step means nobody ever gets half a file.
        image.Write(file + ".tmp", MagickFormat.WebP);
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
