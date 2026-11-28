#region

using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Shared.DTOs;

/// <summary>
/// One item in a wardrobe export. Full fidelity: every user-editable
/// field, every wear counter and date, and every image with its place
/// in the item's gallery.
/// </summary>
public class WardrobeExportItemDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ClothingCategory Category { get; set; }
    public ClothingColour Colour { get; set; }
    public ClothingSize Size { get; set; }
    public string? Notes { get; set; }
    public List<Season> Seasons { get; set; } = new();
    public WearLocation WearLocation { get; set; }
    public bool Favourited { get; set; }
    public int DesiredTimesWornBeforeWash { get; set; }
    public int TimesWornSinceWash { get; set; }
    public int TimesWornTotal { get; set; }

    // Null when the item has never been worn (the stored value is the
    // default date in that case, which means nothing to a reader).
    public DateTime? LastWorn { get; set; }
    public DateTime DateAdded { get; set; }
    public DateTime DateUpdated { get; set; }
    public List<WardrobeExportImageDTO> Images { get; set; } = new();
}

/// <summary>
/// One image in an export. FileName is the image's path inside the
/// export ZIP, or null when its file is no longer on disk — the row is
/// still listed so the export does not silently lose the fact that
/// the item had an image.
/// </summary>
public class WardrobeExportImageDTO
{
    public Guid ImageGuid { get; set; }
    public string? FileName { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>
/// Root of the wardrobe.json file inside a JSON export.
/// </summary>
public class WardrobeExportDTO
{
    public string FormatVersion { get; set; } = "1";
    public DateTime ExportedAt { get; set; }
    public List<WardrobeExportItemDTO> Items { get; set; } = new();

    // No outfit data exists yet, so this is always empty for now. It is
    // part of the format so an export written today still parses once
    // outfits land.
    public List<object> Outfits { get; set; } = new();
}
