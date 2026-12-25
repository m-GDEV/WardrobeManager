using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Photos;

/// <summary>The user's colours that fit the photo best, starting with the biggest part of the clothes. Nothing gets saved.</summary>
public record SuggestedColours(Guid[] ColourIds);

public static class SuggestColours
{
    private const int MostColours = 3;

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/photos/{photoId:guid}/colours", Handle)
        .Produces<SuggestedColours>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid photoId, ClaimsPrincipal login, AppDb db, PhotoStore store, ClothesFinder finder, CancellationToken stop)
    {
        var userId = login.GetUserId();
        if (!await db.ItemPhotos.AnyAsync(p => p.Id == photoId && p.UserId == userId, stop)) return Results.NotFound();

        var colours = await db.Colours.Where(c => c.UserId == userId).OrderBy(c => c.Id).ToArrayAsync(stop);
        // Only the clothes count, so the colour of the floor or the bed doesn't.
        var mask = colours.Length == 0 ? null : await finder.FindAsync(store.Find(photoId).Small, stop);
        return Results.Ok(new SuggestedColours(mask is null ? [] : Choose(mask, colours)));
    }

    internal static Guid[] Choose(ClothesMask mask, Colour[] colours)
    {
        var known = colours.Select(c => Lab.From(Convert.ToByte(c.Hex[1..3], 16), Convert.ToByte(c.Hex[3..5], 16), Convert.ToByte(c.Hex[5..7], 16))).ToArray();
        var votes = new int[colours.Length];
        for (var i = 0; i < mask.Points.Length; i++)
        {
            // Points near the edge mix with the background.
            if (mask.Points[i] < 200) continue;
            var point = Lab.From(mask.Rgb[i * 3], mask.Rgb[i * 3 + 1], mask.Rgb[i * 3 + 2]);
            votes[Enumerable.Range(0, known.Length).MinBy(c => point.DistanceTo(known[c]))]++;
        }

        var all = votes.Sum();
        return [.. votes.Select((count, i) => (count, colours[i].Id)).OrderByDescending(v => v.count)
            // Less than a third is usually a shadow or a fold.
            .Where((v, place) => v.count > 0 && (place == 0 || v.count >= all / 3)).Take(MostColours).Select(v => v.Id)];
    }

    /// <summary>A colour the way people see it: equal steps look equally different.</summary>
    private readonly record struct Lab(double L, double A, double B)
    {
        public static Lab From(byte red, byte green, byte blue)
        {
            double r = Linear(red), g = Linear(green), b = Linear(blue);
            double x = Curve((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.9505);
            var y = Curve(0.2126 * r + 0.7152 * g + 0.0722 * b);
            var z = Curve((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.089);
            return new Lab(116 * y - 16, 500 * (x - y), 200 * (y - z));
        }

        // How light it is counts half, because folds and shadows change that the most.
        public double DistanceTo(Lab other) => 0.5 * Square(L - other.L) + Square(A - other.A) + Square(B - other.B);

        private static double Square(double value) => value * value;
        private static double Linear(byte value) => value / 255.0 is var v && v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        private static double Curve(double value) => value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16 / 116.0;
    }
}
