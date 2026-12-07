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

    /// <summary>
    /// Whether at least one photo has been picked. The quick-add flow
    /// derives its step from this: no photo yet means the photo step,
    /// a photo means the details step.
    /// </summary>
    public bool HasPhotos => NewClothingItem.ImageBase64s.Count > 0;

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

    /// <summary>
    /// Upload images for the new item: up to 5 in total, picked in one
    /// go from the native picker (camera or gallery). The first image
    /// in the list is the primary shown in list views. Oversized files
    /// are skipped, not fatal.
    /// </summary>
    public async Task UploadImage(InputFileChangeEventArgs e)
    {
        try
        {
            // 5MB default max file size
            var maxFileSize = configuration["WM_MAX_IMAGE_UPLOAD_SIZE_IN_MB"];
            int maxFileSizeNum = maxFileSize == null
                ? ProjectConstants.MaxImageSizeInMBFallback
                : Convert.ToInt32(maxFileSize);

            maxFileSizeNum *= 1024 * 1024; // int to megabytes

            foreach (var file in e.GetMultipleFiles(ProjectConstants.MaxImagesPerItem))
            {
                if (NewClothingItem.ImageBase64s.Count >= ProjectConstants.MaxImagesPerItem)
                {
                    notificationService.AddNotification(
                        $"You can upload at most {ProjectConstants.MaxImagesPerItem} images per item.",
                        NotificationType.Warning);
                    break;
                }

                using var img = new MemoryStream();
                await file.OpenReadStream(maxAllowedSize: maxFileSizeNum).CopyToAsync(img);
                var base64 = Convert.ToBase64String(img.ToArray());

                if (base64 == string.Empty)
                {
                    // If the image is too large it become an empty string. This is an edgecase but I can't remember how to reproduce it.
                    notificationService.AddNotification("Image size too large, try again.", NotificationType.Warning);
                    continue;
                }

                NewClothingItem.ImageBase64s.Add(base64);
            }
        }
        catch (IOException ex)
        {
            notificationService.AddNotification($"Error uploading image: {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Retake the photos: clear all captured images so the form
    /// goes back to the upload state; tapping upload again re-opens the
    /// camera. All other fields are left untouched.
    /// </summary>
    public void RetakePhoto()
    {
        NewClothingItem.ImageBase64s.Clear();
    }

    /// <summary>
    /// Drop one picked image from the new item. The remaining images
    /// keep their order; if the primary was removed, the next image
    /// in line becomes the primary.
    /// </summary>
    public void RemoveImage(string imageBase64)
    {
        NewClothingItem.ImageBase64s.Remove(imageBase64);
    }

    /// <summary>
    /// Move a picked image to the front of the list, making it the
    /// primary shown in list views.
    /// </summary>
    public void MakePrimaryImage(string imageBase64)
    {
        if (NewClothingItem.ImageBase64s.Remove(imageBase64))
        {
            NewClothingItem.ImageBase64s.Insert(0, imageBase64);
        }
    }
}