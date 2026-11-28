#region

using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Shared.DTOs;

/// <summary>
/// Data sent when editing an existing clothing item.
/// ImageBase64 is only supplied when the user replaces the image;
/// when it is null the existing image is kept.
/// </summary>
public class EditedClothingItemDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ClothingCategory Category { get; set; } = ClothingCategory.None;
    public ClothingColour Colour { get; set; } = ClothingColour.None;
    public ClothingSize Size { get; set; } = ClothingSize.NotSpecified;
    public string? Notes { get; set; } = null;
    public string? ImageBase64 { get; set; } = null;
    public List<Season> Seasons { get; set; } = new();
}
