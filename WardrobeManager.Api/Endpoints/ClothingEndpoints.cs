#region

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Services.Implementation;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.Models;
using AutoMapper;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.StaticResources;

#endregion

namespace WardrobeManager.Api.Endpoints;

public static class ClothingEndpoints
{
    public static void MapClothingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/clothing").RequireAuthorization();

        group.MapGet("", GetClothingAsync);
        group.MapPost("/add", AddNewClothingItemAsync);
        group.MapPost("/edit", EditClothingItemAsync);
        group.MapPost("/delete", DeleteClothingItemAsync);
        group.MapGet("/deleted", GetDeletedClothingAsync);
        group.MapPost("/restore", RestoreClothingItemAsync);
        group.MapPost("/purge", PurgeClothingItemAsync);
        group.MapPost("/add-images", AddImagesToItemAsync);
        group.MapPost("/set-primary-image", SetPrimaryImageAsync);
        group.MapPost("/delete-image", DeleteImageAsync);
        group.MapGet("/export", ExportClothingAsync);
        // maybe should get a GET request, idc rn
    }

    // ---------------------
    // Get all clothing items
    // ---------------------
    public static async Task<IResult> GetClothingAsync(
        HttpContext context, IClothingService clothingService
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var clothes = await clothingService.GetAllClothingAsync(user.Id);

        return Results.Ok(clothes);
    }

    public static async Task<IResult> AddNewClothingItemAsync(
        [FromBody] NewClothingItemDTO newClothingItem,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var res = StaticValidators.Validate(newClothingItem);
        if (!res.Success)
        {
            return Results.BadRequest(res.Message);
        }
        await clothingService.AddNewClothingItem(user.Id ,newClothingItem);

        return Results.Ok();
    }

    public static async Task<IResult> EditClothingItemAsync(
        [FromBody] EditedClothingItemDTO editedClothingItem,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var res = StaticValidators.Validate(editedClothingItem);
        if (!res.Success)
        {
            return Results.BadRequest(res.Message);
        }

        var updated = await clothingService.EditClothingItem(user.Id, editedClothingItem);
        if (!updated)
        {
            return Results.NotFound($"Clothing item {editedClothingItem.Id} not found.");
        }

        return Results.Ok();
    }
    
    public static async Task<IResult> DeleteClothingItemAsync(
        [FromBody] int itemId,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");
    
        await clothingService.DeleteClothingItem(user.Id ,itemId);

        return Results.Ok();
    }

    // ---------------------
    // ---------------------
    public static async Task<IResult> GetDeletedClothingAsync(
        HttpContext context, IClothingService clothingService
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var clothes = await clothingService.GetDeletedClothingAsync(user.Id);

        return Results.Ok(clothes);
    }

    // ---------------------
    // No-op (200) when the item does not exist or was never deleted.
    // ---------------------
    public static async Task<IResult> RestoreClothingItemAsync(
        [FromBody] int itemId,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        await clothingService.RestoreClothingItem(user.Id, itemId);

        return Results.Ok();
    }

    // ---------------------
    // 404 when the item does not exist; 400 when it exists but was never
    // soft-deleted (purging an active item is refused by design).
    // ---------------------
    public static async Task<IResult> PurgeClothingItemAsync(
        [FromBody] int itemId,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var result = await clothingService.PurgeClothingItem(user.Id, itemId);

        return result switch
        {
            PurgeResult.Purged => Results.Ok(),
            PurgeResult.NotFound => Results.NotFound($"Clothing item {itemId} not found."),
            PurgeResult.NotDeleted => Results.BadRequest(
                $"Clothing item {itemId} is not deleted. Delete it before permanently removing it."),
            _ => Results.BadRequest("Unknown purge result.")
        };
    }

    // ---------------------
    // 404 when the item does not exist; 400 when adding the images would
    // put the item over the per-item image limit.
    // ---------------------
    public static async Task<IResult> AddImagesToItemAsync(
        [FromBody] AddImagesDTO addImages,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var res = StaticValidators.Validate(addImages);
        if (!res.Success)
        {
            return Results.BadRequest(res.Message);
        }

        var result = await clothingService.AddImagesToItem(user.Id, addImages.ItemId, addImages.ImageBase64s);

        return result switch
        {
            AddImagesResult.Added => Results.Ok(),
            AddImagesResult.NotFound => Results.NotFound($"Clothing item {addImages.ItemId} not found."),
            AddImagesResult.TooMany => Results.BadRequest(
                $"Clothing item {addImages.ItemId} can have at most {ProjectConstants.MaxImagesPerItem} images."),
            _ => Results.BadRequest("Unknown add-images result.")
        };
    }

    // ---------------------
    // 404 when the item or the image does not exist.
    // ---------------------
    public static async Task<IResult> SetPrimaryImageAsync(
        [FromBody] SetPrimaryImageDTO setPrimary,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var updated = await clothingService.SetPrimaryImage(user.Id, setPrimary.ItemId, setPrimary.ImageGuid);
        if (!updated)
        {
            return Results.NotFound($"Clothing item {setPrimary.ItemId} or image {setPrimary.ImageGuid} not found.");
        }

        return Results.Ok();
    }

    public static async Task<IResult> DeleteImageAsync(
        [FromBody] DeleteImageDTO deleteImage,
        HttpContext context, IClothingService clothingService, IMapper mapper
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var deleted = await clothingService.DeleteImage(user.Id, deleteImage.ItemId, deleteImage.ImageGuid);
        if (!deleted)
        {
            return Results.NotFound($"Clothing item {deleteImage.ItemId} or image {deleteImage.ImageGuid} not found.");
        }

        return Results.Ok();
    }

    // ---------------------
    // Downloads the user's wardrobe as a file. format=json is a ZIP
    // with a wardrobe.json manifest plus the image files; format=csv
    // is a single flattened file. season limits the export to items
    // tagged with that season — the same filter the wardrobe page
    // applies. Only active items are exported, and only the caller's.
    // ---------------------
    public static async Task<IResult> ExportClothingAsync(
        string? format, string? season,
        HttpContext context, IWardrobeExportService exportService
    )
    {
        User? user = context.Items["user"] as User;
        Debug.Assert(user != null, "Cannot get user");

        var exportFormat = ExportFormat.Json;
        if (format != null && !Enum.TryParse(format, ignoreCase: true, out exportFormat))
        {
            return Results.BadRequest($"Unknown export format '{format}'. Use 'json' or 'csv'.");
        }

        Season? seasonFilter = null;
        if (season != null)
        {
            if (!Enum.TryParse<Season>(season, ignoreCase: true, out var parsed)
                || !SeasonValues.BaseSeasons.Contains(parsed))
            {
                return Results.BadRequest($"Unknown season '{season}'. Use Fall, Winter, Spring or Summer.");
            }
            seasonFilter = parsed;
        }

        var file = await exportService.BuildExportAsync(user.Id, exportFormat, seasonFilter);
        return Results.File(file.Content, file.ContentType, file.FileName);
    }
}