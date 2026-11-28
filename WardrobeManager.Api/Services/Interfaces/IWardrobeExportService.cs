#region

using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Api.Services.Interfaces;

/// <summary>
/// A finished export file: its bytes, content type, and the file name
/// the browser should save it as.
/// </summary>
public record ExportFile(byte[] Content, string ContentType, string FileName);

public interface IWardrobeExportService
{
    // Builds the user's wardrobe export in the requested format,
    // optionally limited to items tagged with one season. Active items
    // only — soft-deleted items are never exported, and the result
    // never contains another user's items.
    Task<ExportFile> BuildExportAsync(string userId, ExportFormat format, Season? seasonFilter);
}
