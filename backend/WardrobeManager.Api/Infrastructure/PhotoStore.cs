namespace WardrobeManager.Api.Infrastructure;

/// <summary>The files of one photo. The versions are made from the original, and the original never changes.</summary>
public record PhotoFolder(string Path)
{
    public string Original => System.IO.Path.Combine(Path, "original");
    public string Large => System.IO.Path.Combine(Path, "large.webp");
    public string Small => System.IO.Path.Combine(Path, "small.webp");

    // Only there once the background is removed.
    public string LargeCutOut => System.IO.Path.Combine(Path, "large-cutout.webp");
    public string SmallCutOut => System.IO.Path.Combine(Path, "small-cutout.webp");

    public void DeleteCutOut()
    {
        if (!Directory.Exists(Path)) return;
        File.Delete(LargeCutOut);
        File.Delete(SmallCutOut);
    }

    public void Delete()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}

/// <summary>Keeps photos in the data folder, one folder for each, named after the photo's id.</summary>
public sealed class PhotoStore
{
    private readonly string _photos;
    private readonly string _unfinished;

    public PhotoStore(string dataFolder)
    {
        _photos = Path.Combine(dataFolder, "photos");
        _unfinished = Path.Combine(_photos, "unfinished");

        // Whatever is still here was cut off when the server stopped.
        if (Directory.Exists(_unfinished)) Directory.Delete(_unfinished, recursive: true);
        Directory.CreateDirectory(_unfinished);
    }

    public PhotoFolder Find(Guid photoId) => new(Path.Combine(_photos, photoId.ToString()));

    public PhotoFolder StartNew() => new(Directory.CreateDirectory(Path.Combine(_unfinished, Guid.NewGuid().ToString())).FullName);

    /// <summary>Moves all files in one step, so a photo is never there by half. Fails if the photo already exists.</summary>
    public PhotoFolder Keep(PhotoFolder unfinished, Guid photoId)
    {
        var folder = Find(photoId);
        Directory.Move(unfinished.Path, folder.Path);
        return folder;
    }
}
