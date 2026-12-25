using System.Globalization;
using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Export;

/// <summary>
/// One ZIP file with everything: wardrobe.json with all data, and a folder with the original photos.
/// It uses names instead of ids, so it makes sense without this app.
/// </summary>
public static class ExportCloset
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        // Keeps accents and emoji readable. The file isn't part of a web page.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Outfits, days and combinations use the number to say which items they have. It's also in the names of the photos.</summary>
    private record ExportedItem(
        int Number, string? Name, string? Type, string? Size, string[] Colours, string[] Seasons, string? Notes, bool IsFavourite, OwnershipStatus Ownership,
        DateTime CreatedAt, DateTime? DeletedAt, string[] Photos);

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/export", Handle)
        .Produces<Stream>(StatusCodes.Status200OK, "application/zip")
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task Handle(ClaimsPrincipal login, HttpResponse response, AppDb db, PhotoStore store, TimeProvider time, CancellationToken stop)
    {
        var userId = login.GetUserId();
        // One look at the database, so an outfit never has an item that isn't in the file.
        await using var transaction = await db.Database.BeginTransactionAsync(stop);
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, stop);
        var categories = await db.Categories.AsNoTracking().Where(c => c.UserId == userId).OrderBy(c => c.ClothingGroup).ThenBy(c => c.Name).ToDictionaryAsync(c => c.Id, stop);
        var colours = await db.Colours.AsNoTracking().Where(c => c.UserId == userId).OrderBy(c => c.Name).ToDictionaryAsync(c => c.Id, stop);
        var seasons = await db.Seasons.AsNoTracking().Where(s => s.UserId == userId).OrderBy(s => s.Id).ToDictionaryAsync(s => s.Id, stop);
        var sizes = await db.Sizes.AsNoTracking().Where(s => s.UserId == userId).OrderBy(s => s.Id).Select(s => s.Name).ToArrayAsync(stop);
        var items = await db.Items.AsNoTracking().Where(i => i.UserId == userId).OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
            .Include(i => i.Photos.OrderBy(p => p.SortOrder)).Include(i => i.Colours).Include(i => i.Seasons).AsSplitQuery().ToArrayAsync(stop);

        var photos = new List<(string Name, Guid Id)>();
        var exportedItems = items.Select((item, i) =>
        {
            var type = item.CategoryId is { } categoryId ? categories[categoryId].Name : null;
            var names = item.Photos.Select((photo, n) => $"photos/{i + 1:0000}-{ForFileName(item.Name ?? type ?? "item")}-{n + 1}.{Ending(photo.Format)}").ToArray();
            photos.AddRange(names.Zip(item.Photos.Select(p => p.Id)));
            return new ExportedItem(i + 1, item.Name, type, item.Size, [.. item.Colours.Select(c => colours[c.ColourId].Name).Order()],
                [.. seasons.Values.Where(s => item.Seasons.Any(x => x.SeasonId == s.Id)).Select(s => s.Name)], item.Notes, item.IsFavourite, item.Ownership,
                item.CreatedAt, item.DeletedAt, names);
        }).ToArray();

        var numbers = items.Index().ToDictionary(i => i.Item.Id, i => i.Index + 1);
        var outfits = await db.Outfits.AsNoTracking().Include(o => o.Items).Where(o => o.UserId == userId).OrderBy(o => o.CreatedAt).ThenBy(o => o.Id).ToArrayAsync(stop);
        var plans = await db.PlannedOutfits.AsNoTracking().Include(p => p.Items).Include(p => p.CopiedFromOutfit).Where(p => p.UserId == userId)
            .OrderBy(p => p.Date).ThenBy(p => p.CreatedAt).ThenBy(p => p.Id).ToArrayAsync(stop);
        var combinations = await db.PreferredCombinations.AsNoTracking().Include(c => c.Items).Where(c => c.UserId == userId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).ToArrayAsync(stop);

        var data = new
        {
            ExportedAt = time.GetUtcNow().UtcDateTime,
            Account = new { user.Name, user.Email },
            Types = categories.Values.Select(c => new { Group = c.ClothingGroup, c.Name }),
            Colours = colours.Values.Select(c => new { c.Name, c.Hex }),
            Seasons = seasons.Values.Select(s => s.Name),
            Sizes = sizes,
            Items = exportedItems,
            Outfits = outfits.Select(o => new { o.Name, o.CreatedAt, ItemNumbers = o.Items.Select(i => numbers[i.ItemId]).Order() }),
            GoWellTogether = combinations.Select(c => c.Items.Select(i => numbers[i.ItemId]).Order()),
            Days = plans.Select(p => new { p.Date, Outfit = p.CopiedFromOutfit?.Name, p.IsSkipped, ItemNumbers = p.Items.Select(i => numbers[i.ItemId]).Order() }),
        };

        await transaction.CommitAsync(stop);

        response.ContentType = "application/zip";
        response.Headers.ContentDisposition = $"attachment; filename=\"wardrobe-{time.GetUtcNow():yyyy-MM-dd}.zip\"";
        response.Headers.CacheControl = "no-store";

        // Goes straight to the browser. A closet can have gigabytes of photos, which would fill the memory or the disk.
        await using var zip = await ZipArchive.CreateAsync(response.Body, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, stop);
        await using (var file = await zip.CreateEntry("wardrobe.json").OpenAsync(stop)) await JsonSerializer.SerializeAsync(file, data, Json, stop);

        foreach (var (name, id) in photos)
        {
            // Photos are already compressed.
            await using var source = File.OpenRead(store.Find(id).Original);
            await using var target = await zip.CreateEntry(name, CompressionLevel.NoCompression).OpenAsync(stop);
            await source.CopyToAsync(target, stop);
        }
    }

    private static string Ending(PhotoFormat format) => format switch { PhotoFormat.Jpeg => "jpg", PhotoFormat.Png => "png", _ => "heic" };

    /// <summary>Only letters and digits, because each system refuses other characters.</summary>
    private static string ForFileName(string text)
    {
        var name = new StringBuilder();
        foreach (var letter in text.Normalize(NormalizationForm.FormD).Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            if (char.IsAsciiLetterOrDigit(letter)) name.Append(char.ToLowerInvariant(letter));
            else if (name.Length > 0 && name[^1] != '-') name.Append('-');
            if (name.Length == 40) break;
        }
        return name.ToString().Trim('-') is { Length: > 0 } result ? result : "item";
    }
}
