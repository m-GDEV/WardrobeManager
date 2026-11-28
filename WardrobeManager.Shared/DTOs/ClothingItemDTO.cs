#region

using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Shared.DTOs;

public class ClothingItemDTO
{
    public int Id { get; set; }
    public string Name { get; set; }
    public ClothingCategory Category { get; set; }
    public ClothingColour Colour { get; set; } = ClothingColour.None;
    public ClothingSize Size { get; set; }
    public string? Notes { get; set; } = null;
    public Guid? ImageGuid { get; set; }
}

