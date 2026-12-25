using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>An item with its main photo. Width and Height are the original's.</summary>
public record ItemSummary(Guid Id, Guid PhotoId, int Width, int Height, DateTime CreatedAt);

public static class GetItems
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/items", Handle)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static Task<ItemSummary[]> Handle(ClaimsPrincipal login, AppDb db, CancellationToken stop)
    {
        var userId = login.GetUserId();
        return (
            from item in db.Items
            where item.UserId == userId
            orderby item.CreatedAt descending, item.Id
            from photo in item.Photos.OrderBy(p => p.SortOrder).Take(1)
            select new ItemSummary(item.Id, photo.Id, photo.Width, photo.Height, item.CreatedAt)).ToArrayAsync(stop);
    }
}
