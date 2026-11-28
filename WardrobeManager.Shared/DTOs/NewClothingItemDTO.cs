#region

using System.ComponentModel.DataAnnotations;
using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Shared.DTOs;

public class NewClothingItemDTO
{
    public string Name { get; set; } = string.Empty;
    public ClothingCategory Category { get; set; }  = ClothingCategory.None;
    public ClothingColour Colour { get; set; } = ClothingColour.None;
    public string? Notes { get; set; } = null;
    public string? ImageBase64 { get; set; } = null;
    public List<string> ImageBase64s { get; set; } = new();
    public ClothingSize Size { get; set; }  = ClothingSize.NotSpecified;
    public List<Season> Seasons { get; set; } = new();
}

