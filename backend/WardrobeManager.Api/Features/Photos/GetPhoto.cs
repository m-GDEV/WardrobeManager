using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Photos;

public static class GetPhoto
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/photos/{photoId:guid}/{size:regex(^(small|large|small-cutout|large-cutout|original)$)}", Handle)
        .Produces<Stream>(StatusCodes.Status200OK, "image/webp", "image/jpeg", "image/png", "image/heic")
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(
        Guid photoId, string size, HttpResponse response, ClaimsPrincipal login, AppDb db, PhotoStore store, CancellationToken stop)
    {
        var userId = login.GetUserId();
        var photo = await db.ItemPhotos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == photoId && p.UserId == userId, stop);
        if (photo is null) return Results.NotFound();

        var files = store.Find(photoId);
        var (path, type) = size switch
        {
            "small" => (files.Small, "image/webp"),
            "large" => (files.Large, "image/webp"),
            "small-cutout" => (files.SmallCutOut, "image/webp"),
            "large-cutout" => (files.LargeCutOut, "image/webp"),
            _ => (files.Original, $"image/{photo.Format.ToString().ToLowerInvariant()}"),
        };

        if (!File.Exists(path)) return Results.NotFound();

        // A photo never changes, so browsers can keep it. Private keeps it out of shared caches.
        response.Headers.CacheControl = "private, max-age=31536000, immutable";
        response.Headers.XContentTypeOptions = "nosniff";
        return Results.File(path, type);
    }
}
