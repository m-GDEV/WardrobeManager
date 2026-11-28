#region

using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Shared.DTOs;

/// <summary>
/// Data sent when editing an existing clothing item. Seasons are the
/// full new set; images are managed through the image endpoints,
/// not this DTO.
/// </summary>
public class EditedClothingItemDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ClothingCategory Category { get; set; } = ClothingCategory.None;
    public ClothingColour Colour { get; set; } = ClothingColour.None;
    public ClothingSize Size { get; set; } = ClothingSize.NotSpecified;
    public string? Notes { get; set; } = null;
    public List<Season> Seasons { get; set; } = new();
}
