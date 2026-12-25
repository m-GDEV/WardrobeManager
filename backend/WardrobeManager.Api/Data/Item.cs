namespace WardrobeManager.Api.Data;

public enum OwnershipStatus { Owned, Considering }

/// <summary>One piece of clothing.</summary>
public class Item
{
    public const int NameMaxLength = 100;
    public const int SizeMaxLength = 30;
    public const int NotesMaxLength = 2000;
    public const int MaxPhotos = 20;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }

    // A new item is only a photo. The rest stays empty until the user fills it in.
    public Guid? CategoryId { get; set; }
    public string? Name { get; set; }
    public string? Size { get; set; }
    public string? Notes { get; set; }
    public bool IsFavourite { get; set; }

    /// <summary>The user is done with this item, even though something is still empty.</summary>
    public bool IsMarkedComplete { get; set; }

    /// <summary>Something the user is still thinking of buying isn't part of the closet, so outfits can't have it.</summary>
    public OwnershipStatus Ownership { get; set; }

    /// <summary>Set while the item is in Recently deleted.</summary>
    public DateTime? DeletedAt { get; set; }

    public List<ItemPhoto> Photos { get; } = [];
    public List<ItemColour> Colours { get; } = [];
    public List<ItemSeason> Seasons { get; } = [];
}
