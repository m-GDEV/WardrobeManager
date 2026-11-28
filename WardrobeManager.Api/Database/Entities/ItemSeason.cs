namespace WardrobeManager.Api.Database.Entities;

// One tagged season for an item. Owned by the item through the
// ClothingItem.ItemSeasons collection; never accessed on its own, so it
// carries no separate repository and no surrogate key — the item plus the
// season identify a row.
public class ItemSeason
{
    public ItemSeason()
    {
    }

    public ItemSeason(int clothingItemId, WardrobeManager.Shared.Enums.Season season)
    {
        ClothingItemId = clothingItemId;
        Season = season;
    }

    public int ClothingItemId { get; set; }
    public WardrobeManager.Shared.Enums.Season Season { get; set; }

    public ClothingItem ClothingItem { get; set; }
}
