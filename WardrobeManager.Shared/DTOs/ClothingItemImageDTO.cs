namespace WardrobeManager.Shared.DTOs;

public class ClothingItemImageDTO
{
    public Guid ImageGuid { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}
