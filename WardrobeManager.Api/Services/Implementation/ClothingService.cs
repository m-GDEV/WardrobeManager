#region

using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories;
using WardrobeManager.Api.Repositories.Interfaces;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Models;
using WardrobeManager.Shared.Services;
using WardrobeManager.Shared.StaticResources;

#endregion

namespace WardrobeManager.Api.Services.Implementation;

public class ClothingService(
    IClothingRepository clothingRepository,
    IMapper mapper,
    IFileService fileService,
    ILogger<ClothingService> logger,
    IMiscMethods miscMethods
)
    : IClothingService
{
    // ---- Methods for multiple clothing items ---
    public async Task<List<ClothingItemDTO>?> GetAllClothingAsync(string userId)
    {
        var res = await clothingRepository.GetAllAsync(userId);
        return mapper.Map<List<ClothingItemDTO>>(res);
    }

    // ---- Methods for one clothing item ---
    public async Task<ClothingItemDTO?> GetClothingItemAsync(string userId, int itemId)
    {
        var res = await clothingRepository.GetAsync(userId, itemId);
        return mapper.Map<ClothingItemDTO>(res);
    }

    public async Task AddNewClothingItem(string userId, NewClothingItemDTO newClothingItem)
    {
        var res = mapper.Map<ClothingItem>(newClothingItem);
        res.ItemSeasons = BuildItemSeasons(newClothingItem.Seasons);

        // The add form sends the image list; a lone single image is still
        // honoured so older clients keep working. First stored image is
        // the primary.
        var base64s = newClothingItem.ImageBase64s.Count > 0
            ? newClothingItem.ImageBase64s.Where(b => miscMethods.IsValidBase64(b)).ToList()
            : (miscMethods.IsValidBase64(newClothingItem.ImageBase64)
                ? new List<string> { newClothingItem.ImageBase64! }
                : new List<string>());
        await StoreImages(res, base64s);

        res.UserId = userId;
        await clothingRepository.CreateAsync(res);
        await clothingRepository.SaveAsync();
    }

    public async Task<bool> EditClothingItem(string userId, EditedClothingItemDTO editedClothingItem)
    {
        var existingItem = await clothingRepository.GetAsync(userId, editedClothingItem.Id);
        if (existingItem == null)
        {
            logger.LogInformation($"Clothing item {editedClothingItem.Id} not found");
            return false;
        }

        // Map the editable fields onto the existing item (Id, User and
        // ImageGuid are ignored by the mapping — the image is handled below)
        mapper.Map(editedClothingItem, existingItem);
        existingItem.DateUpdated = DateTime.UtcNow;

        // The season set is replaced wholesale: rows for seasons that were
        // dropped are deleted, new ones are added.
        existingItem.ItemSeasons.Clear();
        existingItem.ItemSeasons.AddRange(BuildItemSeasons(editedClothingItem.Seasons));

        await clothingRepository.SaveAsync();
        return true;
    }

    public async Task<AddImagesResult> AddImagesToItem(string userId, int itemId, List<string> imageBase64s)
    {
        var item = await clothingRepository.GetAsync(userId, itemId);
        if (item == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return AddImagesResult.NotFound;
        }

        var valid = imageBase64s.Where(b => miscMethods.IsValidBase64(b)).ToList();
        if (item.Images.Count + valid.Count > ProjectConstants.MaxImagesPerItem)
        {
            logger.LogInformation($"Clothing item {itemId} already has {item.Images.Count} images, refusing to add {valid.Count} more");
            return AddImagesResult.TooMany;
        }

        await StoreImages(item, valid);

        await clothingRepository.SaveAsync();
        return AddImagesResult.Added;
    }

    public async Task<bool> SetPrimaryImage(string userId, int itemId, Guid imageGuid)
    {
        var item = await clothingRepository.GetAsync(userId, itemId);
        if (item == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return false;
        }

        var row = item.Images.FirstOrDefault(i => i.ImageGuid == imageGuid);
        if (row == null)
        {
            logger.LogInformation($"Clothing item {itemId} has no image {imageGuid}");
            return false;
        }

        foreach (var image in item.Images)
        {
            image.IsPrimary = false;
        }
        row.IsPrimary = true;
        item.ImageGuid = imageGuid;

        await clothingRepository.SaveAsync();
        return true;
    }

    public async Task<bool> DeleteImage(string userId, int itemId, Guid imageGuid)
    {
        var item = await clothingRepository.GetAsync(userId, itemId);
        if (item == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return false;
        }

        var row = item.Images.FirstOrDefault(i => i.ImageGuid == imageGuid);
        if (row == null)
        {
            logger.LogInformation($"Clothing item {itemId} has no image {imageGuid}");
            return false;
        }

        var wasPrimary = row.IsPrimary;
        item.Images.Remove(row);
        if (wasPrimary)
        {
            // Removing the primary promotes the earliest remaining image
            // so the item keeps a primary (and a list-view image).
            var next = item.Images.OrderBy(i => i.SortOrder).FirstOrDefault();
            if (next != null)
            {
                next.IsPrimary = true;
                item.ImageGuid = next.ImageGuid;
            }
            else
            {
                item.ImageGuid = null;
            }
        }

        await clothingRepository.SaveAsync();
        await fileService.DeleteImage(imageGuid);
        return true;
    }

    public async Task<List<ClothingItemDTO>?> GetDeletedClothingAsync(string userId)
    {
        var res = await clothingRepository.GetDeletedAsync(userId);
        return mapper.Map<List<ClothingItemDTO>>(res);
    }

    public async Task DeleteClothingItem(string userId, int itemId)
    {
        // Soft delete. The row and its image stay in place so the item can
        // be restored; only an explicit purge removes them.
        var res = await clothingRepository.GetAsyncIncludingDeleted(userId, itemId);
        if (res == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return;
        }

        if (res.DeletedAt != null)
        {
            logger.LogInformation($"Clothing item {itemId} is already deleted");
            return;
        }

        res.DeletedAt = DateTime.UtcNow;
        res.DateUpdated = DateTime.UtcNow;
        await clothingRepository.SaveAsync();
    }

    public async Task<bool> RestoreClothingItem(string userId, int itemId)
    {
        var res = await clothingRepository.GetAsyncIncludingDeleted(userId, itemId);
        if (res == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return false;
        }

        if (res.DeletedAt == null)
        {
            logger.LogInformation($"Clothing item {itemId} is not deleted");
            return false;
        }

        res.DeletedAt = null;
        res.DateUpdated = DateTime.UtcNow;
        await clothingRepository.SaveAsync();
        return true;
    }

    public async Task<PurgeResult> PurgeClothingItem(string userId, int itemId)
    {
        var res = await clothingRepository.GetAsyncIncludingDeleted(userId, itemId);
        if (res == null)
        {
            logger.LogInformation($"Clothing item {itemId} not found");
            return PurgeResult.NotFound;
        }

        if (res.DeletedAt == null)
        {
            // Refuse: purging an active item would silently destroy data
            // the user never chose to delete.
            logger.LogInformation($"Clothing item {itemId} is not deleted, refusing to purge");
            return PurgeResult.NotDeleted;
        }

        clothingRepository.Remove(res);
        await clothingRepository.SaveAsync();
        foreach (var image in res.Images)
        {
            await fileService.DeleteImage(image.ImageGuid);
        }

        return PurgeResult.Purged;
    }

    // Stores each supplied image on disk and records it on the item, in
    // order. Callers pass already-validated base64 strings. The first
    // image stored on an item with no images becomes its primary, and
    // the legacy ImageGuid column is kept in sync with the primary so
    // list views keep working.
    private async Task StoreImages(ClothingItem item, List<string> imageBase64s)
    {
        var order = item.Images.Count == 0 ? 0 : item.Images.Max(i => i.SortOrder) + 1;
        foreach (var base64 in imageBase64s)
        {
            var guid = Guid.NewGuid();
            // decode and save file to place on disk with guid as name
            await fileService.SaveImage(guid, base64);
            var isPrimary = item.Images.Count == 0;
            item.Images.Add(new ClothingItemImage
            {
                ImageGuid = guid,
                IsPrimary = isPrimary,
                SortOrder = order++,
            });
            if (isPrimary)
            {
                item.ImageGuid = guid;
            }
        }
    }

    // Normalizes a requested season list into the rows to store: combined
    // values expand to their base seasons, duplicates collapse, and the
    // result is ordered Fall, Winter, Spring, Summer.
    private static List<ItemSeason> BuildItemSeasons(IEnumerable<Season> seasons) =>
        seasons
            .SelectMany(SeasonValues.Expand)
            .Distinct()
            .OrderBy(s => Array.IndexOf(SeasonValues.BaseSeasons, s))
            .Select(s => new ItemSeason { Season = s })
            .ToList();
}