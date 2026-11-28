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

    public async Task DeleteClothingItem(string userId, int itemId)
    {
        var res = await clothingRepository.GetAsync(userId, itemId);
        if (res != null)
        {
            clothingRepository.Remove(res);
            await clothingRepository.SaveAsync();
            if (res.ImageGuid != null)
            {
                await fileService.DeleteImage((Guid)res.ImageGuid);
            }
        }
        else
        {
            logger.LogInformation($"Clothing item {itemId} not found");
        }
    }
}