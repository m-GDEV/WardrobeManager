namespace WardrobeManager.Shared.DTOs;

public class AddImagesDTO
{
    public int ItemId { get; set; }
    public List<string> ImageBase64s { get; set; } = new();
}
