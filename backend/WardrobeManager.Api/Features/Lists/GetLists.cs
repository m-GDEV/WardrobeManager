using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Lists;

public record CategorySummary(Guid Id, ClothingGroup Group, string Name, bool IsDefaultForGroup, int ItemCount);

public record ColourSummary(Guid Id, string Name, string Hex, int ItemCount);

public record SeasonSummary(Guid Id, string Name, int ItemCount);

public record SizeSummary(Guid Id, string Name, int ItemCount);

public record AllLists(CategorySummary[] Categories, ColourSummary[] Colours, SeasonSummary[] Seasons, SizeSummary[] Sizes);

/// <summary>Everything an item can be sorted by. They're short and always needed together.</summary>
public static class GetLists
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/lists", Handle)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<AllLists> Handle(ClaimsPrincipal login, AppDb db, CancellationToken stop)
    {
        var userId = login.GetUserId();
        var categories = await db.Categories.Where(c => c.UserId == userId).OrderBy(c => c.Name)
            .Select(c => new CategorySummary(c.Id, c.ClothingGroup, c.Name, c.IsDefaultForGroup, db.Items.Count(i => i.CategoryId == c.Id)))
            .ToArrayAsync(stop);
        return new AllLists(
            // The default one goes last, because the others say more.
            [.. categories.OrderBy(c => c.Group).ThenBy(c => c.IsDefaultForGroup)],
            await db.Colours.Where(c => c.UserId == userId).OrderBy(c => c.Name)
                .Select(c => new ColourSummary(c.Id, c.Name, c.Hex, db.ItemColours.Count(i => i.ColourId == c.Id)))
                .ToArrayAsync(stop),
            await db.Seasons.Where(s => s.UserId == userId).OrderBy(s => s.Id)
                .Select(s => new SeasonSummary(s.Id, s.Name, db.ItemSeasons.Count(i => i.SeasonId == s.Id)))
                .ToArrayAsync(stop),
            await db.Sizes.Where(s => s.UserId == userId).OrderBy(s => s.Id)
                .Select(s => new SizeSummary(s.Id, s.Name, db.Items.Count(i => i.UserId == userId && i.Size == s.Name)))
                .ToArrayAsync(stop));
    }
}
