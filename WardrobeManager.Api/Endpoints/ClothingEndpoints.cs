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
        // TS-021: soft-deleted items — list, restore, permanently delete.
        group.MapGet("/deleted", GetDeletedClothingAsync);
        group.MapPost("/restore", RestoreClothingItemAsync);
        group.MapPost("/purge", PurgeClothingItemAsync);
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
    // Get soft-deleted clothing items (TS-021)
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
    // Restore a soft-deleted clothing item (TS-021).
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
    // Permanently delete a soft-deleted clothing item (TS-021).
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
}