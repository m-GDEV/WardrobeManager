using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Account;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Backgrounds;

public record ChangeBackgroundRequest([Required] bool? IsRemoved);

public record BackgroundSettingRequest([Required] bool? RemoveByDefault);

public static class ChangeBackground
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPut("/photos/{photoId:guid}/background", Change).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapPut("/me/backgrounds", ChangeSetting).Produces<Me>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    /// <summary>Removes the background, tries again after it failed, or brings the background back.</summary>
    private static async Task<IResult> Change(
        Guid photoId, ChangeBackgroundRequest request, ClaimsPrincipal login, AppDb db, PhotoStore store, BackgroundRemover remover)
    {
        var userId = login.GetUserId();
        if (await db.ItemPhotos.SingleOrDefaultAsync(p => p.Id == photoId && p.UserId == userId) is not { } photo) return Results.NotFound();

        if (request.IsRemoved == true)
        {
            if (photo.Background == BackgroundRemovalStatus.Done) return Results.NoContent();
            photo.Background = BackgroundRemovalStatus.Pending;
            await db.SaveChangesAsync();
            remover.Wake();
        }
        else
        {
            photo.Background = BackgroundRemovalStatus.NotRequested;
            await db.SaveChangesAsync();
            store.Find(photoId).DeleteCutOut();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ChangeSetting(BackgroundSettingRequest request, ClaimsPrincipal login, UserManager<User> users)
    {
        if (await users.GetUserAsync(login) is not { } user) return Results.Unauthorized();
        user.RemoveBackgroundsByDefault = request.RemoveByDefault!.Value;
        var result = await users.UpdateAsync(user);
        return result.Succeeded
            ? Results.Ok(Me.From(user))
            : Results.Problem("Your account was changed somewhere else at the same moment. Try again.", statusCode: StatusCodes.Status409Conflict);
    }
}
