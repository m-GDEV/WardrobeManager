#region

using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Models;

#endregion

namespace WardrobeManager.Api.Services.Interfaces;

/// <summary>
/// Outcome of an attempt to permanently delete (purge) an item.
/// </summary>
public enum PurgeResult
{
    // The item was soft-deleted and has now been permanently removed.
    Purged,
    // No item with that id exists for this user.
    NotFound,
    // The item exists but was never soft-deleted; purging it would
    // silently destroy an active item, so it was left alone.
    NotDeleted
}

/// <summary>
/// Outcome of an attempt to add images to an item.
/// </summary>
public enum AddImagesResult
{
    // The images were stored.
    Added,
    // No item with that id exists for this user.
    NotFound,
    // Adding them would put the item over the per-item image limit, so
    // nothing was stored.
    TooMany
}

public interface IClothingService
{
    Task<List<ClothingItemDTO>?> GetAllClothingAsync(string userId);

    Task<ClothingItemDTO?> GetClothingItemAsync(string userId, int itemId);
    Task AddNewClothingItem(string userId, NewClothingItemDTO newNewClothingItem);
    Task<bool> EditClothingItem(string userId, EditedClothingItemDTO editedClothingItem);

    // Soft delete. Sets DeletedAt; the row and its image stay in place so
    // the item can be restored. Deleting an already-deleted or nonexistent
    // item is a no-op.
    Task DeleteClothingItem(string userId, int itemId);

    Task<List<ClothingItemDTO>?> GetDeletedClothingAsync(string userId);

    // Clears DeletedAt. Restoring a non-deleted or nonexistent item is a
    // no-op and returns false.
    Task<bool> RestoreClothingItem(string userId, int itemId);

    // Permanently removes an already soft-deleted item (row + image).
    // Refuses active items — see PurgeResult.NotDeleted.
    Task<PurgeResult> PurgeClothingItem(string userId, int itemId);

    // Appends images to an item. The first image added to an item with
    // no images becomes its primary. Refuses when the item would end up
    // over the per-item image limit — see AddImagesResult.TooMany.
    Task<AddImagesResult> AddImagesToItem(string userId, int itemId, List<string> imageBase64s);

    // Makes one of the item's images the primary (what list views show).
    // Returns false when the item or the image does not exist.
    Task<bool> SetPrimaryImage(string userId, int itemId, Guid imageGuid);

    // Removes one image from an item and moves its file to the deleted
    // folder. Removing the primary promotes the earliest remaining image.
    // Returns false when the item or the image does not exist.
    Task<bool> DeleteImage(string userId, int itemId, Guid imageGuid);
}
