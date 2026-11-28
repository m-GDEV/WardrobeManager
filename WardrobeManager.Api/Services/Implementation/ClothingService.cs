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
        Guid? newItemGuid = null;
        if (miscMethods.IsValidBase64(newClothingItem.ImageBase64))
        {
            newItemGuid = Guid.NewGuid();
            // decode and save file to place on disk with guid as name
            await fileService.SaveImage(newItemGuid, newClothingItem.ImageBase64!);
        }

        res.UserId = userId;
        res.ImageGuid = newItemGuid;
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

        if (miscMethods.IsValidBase64(editedClothingItem.ImageBase64))
        {
            var oldImageGuid = existingItem.ImageGuid;
            var newItemGuid = Guid.NewGuid();
            // decode and save file to place on disk with guid as name
            await fileService.SaveImage(newItemGuid, editedClothingItem.ImageBase64!);
            existingItem.ImageGuid = newItemGuid;
            if (oldImageGuid != null)
            {
                await fileService.DeleteImage((Guid)oldImageGuid);
            }
        }

        await clothingRepository.SaveAsync();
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
        if (res.ImageGuid != null)
        {
            await fileService.DeleteImage((Guid)res.ImageGuid);
        }

        return PurgeResult.Purged;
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