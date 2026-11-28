#region

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories.Interfaces;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Api.Services.Implementation;

/// <summary>
/// Builds wardrobe exports. The JSON variant is a ZIP with a
/// wardrobe.json manifest plus the item image files; the CSV variant is
/// a single flattened file, one row per item. Both are built fully in
/// memory — a wardrobe is small, and a file on disk would be one more
/// thing to clean up.
/// </summary>
public class WardrobeExportService(
    IClothingRepository clothingRepository,
    IFileService fileService
) : IWardrobeExportService
{
    // Enums serialize as readable names, not numbers, so the export is
    // useful without the app's source next to it.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private const string ZipContentType = "application/zip";
    private const string CsvContentType = "text/csv";

    public async Task<ExportFile> BuildExportAsync(string userId, ExportFormat format, Season? seasonFilter)
    {
        var items = await clothingRepository.GetAllAsync(userId);

        if (seasonFilter != null)
        {
            items = items
                .Where(item => item.ItemSeasons.Any(s => s.Season == seasonFilter.Value))
                .ToList();
        }

        var stamp = DateTime.UtcNow.ToString("yyyy-MM-dd");

        return format switch
        {
            ExportFormat.Json => new ExportFile(
                await BuildJsonZipAsync(items),
                ZipContentType,
                $"wardrobe-export-{stamp}.zip"),
            ExportFormat.Csv => new ExportFile(
                BuildCsv(items),
                CsvContentType,
                $"wardrobe-export-{stamp}.csv"),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown export format.")
        };
    }

    // The manifest first, then one entry per image file that is still
    // on disk. An image whose file is gone keeps its row in the manifest
    // (with no file name) so the export does not silently lose it.
    private async Task<byte[]> BuildJsonZipAsync(List<ClothingItem> items)
    {
        var export = new WardrobeExportDTO
        {
            ExportedAt = DateTime.UtcNow,
            Items = new List<WardrobeExportItemDTO>()
        };

        var files = new List<(string FileName, byte[] Bytes)>();

        foreach (var item in items)
        {
            var itemDto = MapItem(item);
            foreach (var image in itemDto.Images)
            {
                if (!await fileService.ImageExists(image.ImageGuid))
                {
                    continue;
                }

                var bytes = await fileService.GetImage(image.ImageGuid.ToString());
                var fileName = $"images/{image.ImageGuid}{DetectExtension(bytes)}";
                image.FileName = fileName;
                files.Add((fileName, bytes));
            }
            export.Items.Add(itemDto);
        }

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifest = archive.CreateEntry("wardrobe.json", CompressionLevel.Optimal);
            await using (var entryStream = manifest.Open())
            {
                await JsonSerializer.SerializeAsync(entryStream, export, JsonOptions);
            }

            foreach (var (fileName, bytes) in files)
            {
                var entry = archive.CreateEntry(fileName, CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(bytes);
            }
        }

        return stream.ToArray();
    }

    private static WardrobeExportItemDTO MapItem(ClothingItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Category = item.Category,
        Colour = item.Colour,
        Size = item.Size,
        Notes = item.Notes,
        Seasons = item.ItemSeasons
            .Select(s => s.Season)
            .OrderBy(s => Array.IndexOf(SeasonValues.BaseSeasons, s))
            .ToList(),
        WearLocation = item.WearLocation,
        Favourited = item.Favourited,
        DesiredTimesWornBeforeWash = item.DesiredTimesWornBeforeWash,
        TimesWornSinceWash = item.TimesWornSinceWash,
        TimesWornTotal = item.TimesWornTotal,
        LastWorn = item.LastWorn == default ? null : item.LastWorn,
        DateAdded = item.DateAdded,
        DateUpdated = item.DateUpdated,
        Images = item.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new WardrobeExportImageDTO
            {
                ImageGuid = i.ImageGuid,
                IsPrimary = i.IsPrimary,
                SortOrder = i.SortOrder
            })
            .ToList()
    };

    // One row per item. Seasons and image guids are semicolon-joined
    // inside their cell so the row count stays one-per-item.
    private static byte[] BuildCsv(List<ClothingItem> items)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",",
            "Id", "Name", "Category", "Colour", "Size", "Notes", "Seasons",
            "WearLocation", "Favourited", "DesiredTimesWornBeforeWash",
            "TimesWornSinceWash", "TimesWornTotal", "LastWorn",
            "DateAdded", "DateUpdated", "ImageGuids", "PrimaryImageGuid"));

        foreach (var item in items)
        {
            var primary = item.Images.FirstOrDefault(i => i.IsPrimary);
            builder.AppendLine(string.Join(",",
                Escape(item.Id),
                Escape(item.Name),
                Escape(item.Category),
                Escape(item.Colour),
                Escape(item.Size),
                Escape(item.Notes),
                Escape(string.Join("; ", item.ItemSeasons
                    .Select(s => s.Season)
                    .OrderBy(s => Array.IndexOf(SeasonValues.BaseSeasons, s)))),
                Escape(item.WearLocation),
                Escape(item.Favourited),
                Escape(item.DesiredTimesWornBeforeWash),
                Escape(item.TimesWornSinceWash),
                Escape(item.TimesWornTotal),
                Escape(item.LastWorn == default ? null : item.LastWorn.ToString("o")),
                Escape(item.DateAdded.ToString("o")),
                Escape(item.DateUpdated.ToString("o")),
                Escape(string.Join("; ", item.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => i.ImageGuid))),
                Escape(primary?.ImageGuid)));
        }

        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    // A field only needs quoting when it could break the row: a comma,
    // a quote, or a line break inside it. Quotes inside a quoted field
    // are doubled.
    private static string Escape(object? value)
    {
        var text = value switch
        {
            null => string.Empty,
            DateTime date => date.ToString("o"),
            _ => value.ToString() ?? string.Empty
        };

        return text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }

    // Stored images have no extension on disk, so the format is read
    // off the first bytes. Unknown content gets no extension rather
    // than a wrong one.
    internal static string DetectExtension(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return ".jpg";
        }

        if (bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            return ".png";
        }

        if (bytes.Length >= 4 && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38)
        {
            return ".gif";
        }

        if (bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
        {
            return ".webp";
        }

        return string.Empty;
    }
}
