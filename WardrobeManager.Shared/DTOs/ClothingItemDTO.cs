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
    // Null = active item; otherwise the UTC time it was soft-deleted.
    public DateTime? DeletedAt { get; set; } = null;
    public List<Season> Seasons { get; set; } = new();
    public List<ClothingItemImageDTO> Images { get; set; } = new();
}

