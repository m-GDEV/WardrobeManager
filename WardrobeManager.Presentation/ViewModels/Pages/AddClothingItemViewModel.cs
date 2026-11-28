using Blazing.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.AspNetCore.Components.Forms;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Services;
using WardrobeManager.Shared.StaticResources;

namespace WardrobeManager.Presentation.ViewModels.Pages;

[ViewModelDefinition(Lifetime = ServiceLifetime.Scoped)]
public partial class AddClothingItemViewModel(
    IApiService apiService,
    INotificationService notificationService,
    IMiscMethods miscMethods,
    IConfiguration configuration
)
    : ViewModelBase
{
    // Public Properties
    [ObservableProperty] private NewClothingItemDTO _newClothingItem = new();

    public string GetNameWithSpacesAndEmoji<T>(T value) where T : Enum
        => miscMethods.GetNameWithSpacesFromEnum(value);
    
    public ICollection<ClothingCategory> ClothingCategories { get; set; } =
        miscMethods.ConvertEnumToCollection<ClothingCategory>();

    public ICollection<ClothingColour> ClothingColours { get; set; } =
        miscMethods.ConvertEnumToCollection<ClothingColour>();

    public ICollection<ClothingSize> ClothingSizes { get; set; } = miscMethods.ConvertEnumToCollection<ClothingSize>();

    public ICollection<Season> Seasons { get; set; } = SeasonValues.BaseSeasons;

    /// <summary>
    /// Toggles a season on the new item: checking adds it, unchecking removes it.
    /// </summary>
    public void ToggleSeason(Season season)
    {
        if (NewClothingItem.Seasons.Contains(season))
        {
            NewClothingItem.Seasons.Remove(season);
        }
        else
        {
            NewClothingItem.Seasons.Add(season);
        }
    }

    public async Task SubmitAsync()
    {
        // Crude error checking, in the future i'd prefer to use a form with error validation
        var res = StaticValidators.Validate<NewClothingItemDTO>(NewClothingItem);
        if (!res.Success)
        {
            notificationService.AddNotification(res.Message, NotificationType.Error);
            return;
        }

        await apiService.AddNewClothingItemAsync(NewClothingItem);
        notificationService.AddNotification($"Clothing Item \"{NewClothingItem.Name}\" Added!",
            NotificationType.Success);
        NewClothingItem = new NewClothingItemDTO();
    }

    public async Task UploadImage(InputFileChangeEventArgs e)
    {
        try
        {
            var img = new MemoryStream();

            // 5MB default max file size
            var maxFileSize = configuration["WM_MAX_IMAGE_UPLOAD_SIZE_IN_MB"];
            int maxFileSizeNum = maxFileSize == null
                ? ProjectConstants.MaxImageSizeInMBFallback
                : Convert.ToInt32(maxFileSize);

            maxFileSizeNum *= 1024 * 1024; // int to megabytes

            await e.File.OpenReadStream(maxAllowedSize: maxFileSizeNum).CopyToAsync(img);

            NewClothingItem.ImageBase64 = Convert.ToBase64String(img.ToArray());

            if (NewClothingItem.ImageBase64 == string.Empty)
            {
                // If the image is too large it become an empty string. This is an edgecase but I can't remember how to reproduce it.
                notificationService.AddNotification("Image size too large, try again.", NotificationType.Warning);
            }
        }
        catch (IOException ex)
        {
            notificationService.AddNotification($"Error uploading image: {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Retake the photo: clear the captured image so the form
    /// goes back to the upload state; tapping upload again re-opens the
    /// camera. All other fields are left untouched.
    /// </summary>
    public void RetakePhoto()
    {
        NewClothingItem.ImageBase64 = null;
    }
}