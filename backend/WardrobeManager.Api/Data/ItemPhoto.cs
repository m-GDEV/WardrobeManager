namespace WardrobeManager.Api.Data;

public enum PhotoFormat { Jpeg, Png, Heic }

public enum BackgroundRemovalStatus { NotRequested, Pending, Done, Failed }

public class ItemPhoto
{
    public Guid Id { get; init; }
    public Guid ItemId { get; init; }

    /// <summary>The same as the item's owner. The database makes sure of that.</summary>
    public required Guid UserId { get; init; }

    /// <summary>The first photo is the main one.</summary>
    public int SortOrder { get; set; }

    /// <summary>Chosen by the app, so sending an upload again doesn't add the photo twice.</summary>
    public required Guid UploadId { get; init; }

    /// <summary>SHA-256 of the original.</summary>
    public required string FileHash { get; init; }

    public required PhotoFormat Format { get; init; }

    /// <summary>The size of the original the way it's meant to be seen, so after rotating it.</summary>
    public required int Width { get; init; }
    public required int Height { get; init; }

    public DateTime CreatedAt { get; init; }

    public BackgroundRemovalStatus Background { get; set; }
}
