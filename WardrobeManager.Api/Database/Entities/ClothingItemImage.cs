namespace WardrobeManager.Api.Database.Entities;

// One stored image for an item. Owned by the item through the
// ClothingItem.Images collection; never accessed on its own, so it
// carries no separate repository and no surrogate key — the item plus
// the image guid identify a row. Exactly one row per item is primary;
// the primary is what list views show.
public class ClothingItemImage
{
    public ClothingItemImage()
    {
    }

    public ClothingItemImage(int clothingItemId, Guid imageGuid, bool isPrimary, int sortOrder)
    {
        ClothingItemId = clothingItemId;
        ImageGuid = imageGuid;
        IsPrimary = isPrimary;
        SortOrder = sortOrder;
    }

    public int ClothingItemId { get; set; }
    public Guid ImageGuid { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }

    public ClothingItem ClothingItem { get; set; }
}
