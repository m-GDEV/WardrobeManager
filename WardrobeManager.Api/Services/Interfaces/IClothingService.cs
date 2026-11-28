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

public interface IClothingService
{
    Task<List<ClothingItemDTO>?> GetAllClothingAsync(string userId);

    Task<ClothingItemDTO?> GetClothingItemAsync(string userId, int itemId);
    Task AddNewClothingItem(string userId, NewClothingItemDTO newNewClothingItem);
    Task<bool> EditClothingItem(string userId, EditedClothingItemDTO editedClothingItem);

    // TS-021: soft delete. Sets DeletedAt; the row and its image stay in
    // place so the item can be restored. Deleting an already-deleted or
    // nonexistent item is a no-op.
    Task DeleteClothingItem(string userId, int itemId);

    // TS-021: soft-deleted items only, most recently deleted first.
    Task<List<ClothingItemDTO>?> GetDeletedClothingAsync(string userId);

    // TS-021: clears DeletedAt. Restoring a non-deleted or nonexistent
    // item is a no-op and returns false.
    Task<bool> RestoreClothingItem(string userId, int itemId);

    // TS-021: permanently removes an already soft-deleted item (row +
    // image). Refuses active items — see PurgeResult.NotDeleted.
    Task<PurgeResult> PurgeClothingItem(string userId, int itemId);
}
