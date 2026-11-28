using Blazing.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Services;
using WardrobeManager.Shared.StaticResources;

namespace WardrobeManager.Presentation.ViewModels.Pages;

[ViewModelDefinition(Lifetime = ServiceLifetime.Scoped)]
public partial class WardrobeViewModel(
    IApiService apiService,
    INotificationService notificationService,
    IMiscMethods miscMethods,
    IConfiguration configuration
)
    : ViewModelBase
{
    // Public Properties
    [ObservableProperty] private List<ClothingItemDTO>? _clothingItems;

    [ObservableProperty]
    private Dictionary<int, ShowActionDialog> _actionDialogStates = new Dictionary<int, ShowActionDialog>();

    // The item currently being edited. Only one edit dialog is
    // open at a time, so a single shared draft is enough. It is a copy of
    // the item's values — cancelling discards it without touching the
    // saved item.
    [ObservableProperty] private EditedClothingItemDTO _editedItem = new();

    // The images of the item being edited, shown as a gallery in the
    // edit dialog. A copy of the saved rows — image actions apply
    // immediately through the API and then refresh this list.
    [ObservableProperty] private List<ClothingItemImageDTO> _editingImages = new();

    // The image awaiting delete confirmation in the edit dialog.
    [ObservableProperty] private Guid? _pendingDeleteImageGuid;

    [ObservableProperty] private bool _showDeleteImageDialog;

    public string GetNameWithSpacesAndEmoji<T>(T value) where T : Enum
        => miscMethods.GetNameWithSpacesFromEnum(value);

    public ICollection<ClothingCategory> ClothingCategories { get; set; } =
        miscMethods.ConvertEnumToCollection<ClothingCategory>();

    public ICollection<ClothingColour> ClothingColours { get; set; } =
        miscMethods.ConvertEnumToCollection<ClothingColour>();

    public ICollection<ClothingSize> ClothingSizes { get; set; } =
        miscMethods.ConvertEnumToCollection<ClothingSize>();

    public ICollection<Season> Seasons { get; set; } = SeasonValues.BaseSeasons;

    /// <summary>
    /// Season to show only items tagged with. None shows everything.
    /// </summary>
    [ObservableProperty] private Season _seasonFilter = Season.None;

    // True while an export is being built and downloaded. The buttons
    // are disabled for that time so the same export is not started twice.
    [ObservableProperty] private bool _isExporting;

    public List<Season> SeasonFilterOptions { get; } =
        new() { Season.None, Season.Fall, Season.Winter, Season.Spring, Season.Summer };

    /// <summary>
    /// Display name for a season in the filter dropdown. None means no
    /// filter, so it reads as "All seasons" instead of "None".
    /// </summary>
    public string GetSeasonFilterDisplay(Season season) =>
        season == Season.None ? "All seasons" : GetNameWithSpacesAndEmoji(season);

    /// <summary>
    /// The wardrobe list with the season filter applied. An item tagged
    /// with several seasons shows up under each of them.
    /// </summary>
    public List<ClothingItemDTO> FilteredClothingItems
    {
        get
        {
            if (ClothingItems == null)
            {
                return new List<ClothingItemDTO>();
            }

            if (SeasonFilter == Season.None)
            {
                return ClothingItems;
            }

            return ClothingItems.Where(item => item.Seasons.Contains(SeasonFilter)).ToList();
        }
    }

    /// <summary>
    /// Toggles a season on the item being edited: checking adds it,
    /// unchecking removes it.
    /// </summary>
    public void ToggleSeason(Season season)
    {
        if (EditedItem.Seasons.Contains(season))
        {
            EditedItem.Seasons.Remove(season);
        }
        else
        {
            EditedItem.Seasons.Add(season);
        }
    }

    public override async Task OnInitializedAsync()
    {
        await FetchItemAndUpdate();
    }

    public async Task FetchItemAndUpdate()
    {
        ClothingItems = await apiService.GetAllClothingItemsAsync();
        // Rebuild the dialog states, preserving the state of items that are
        // still present and dropping states for removed items. The states
        // must NOT be reset here: the edit dialog's content component
        // (NewOrEditItemSection) shares this ViewModel, so opening the
        // dialog initialises it, which re-runs OnInitializedAsync, which
        // calls this method — resetting the states here closed the edit
        // dialog the moment it opened.
        var states = new Dictionary<int, ShowActionDialog>();
        foreach (var item in ClothingItems)
        {
            states.Add(item.Id, ActionDialogStates.TryGetValue(item.Id, out var existing)
                ? existing
                : new ShowActionDialog());
        }
        ActionDialogStates = states;
    }

    public async Task RemoveItem(int itemId)
    {
        await apiService.DeleteClothingItemAsync(itemId);
        await FetchItemAndUpdate();
    }

    /// <summary>
    /// Start editing an item: copy its current values into the edit draft
    /// and open the edit dialog for it.
    /// </summary>
    public void BeginEdit(ClothingItemDTO item)
    {
        EditedItem = new EditedClothingItemDTO
        {
            Id = item.Id,
            Name = item.Name,
            Category = item.Category,
            Colour = item.Colour,
            Size = item.Size,
            Notes = item.Notes,
            Seasons = new List<Season>(item.Seasons),
        };
        EditingImages = new List<ClothingItemImageDTO>(item.Images);
        UpdateActionDialogState(item.Id, ActionType.Edit, true);
    }

    /// <summary>
    /// Save the edit draft. Returns false (and shows an error) when
    /// validation fails; the dialog stays open so the user can fix it.
    /// </summary>
    public async Task<bool> SubmitEditAsync()
    {
        var res = StaticValidators.Validate<EditedClothingItemDTO>(EditedItem);
        if (!res.Success)
        {
            notificationService.AddNotification(res.Message, NotificationType.Error);
            return false;
        }

        try
        {
            await apiService.EditClothingItemAsync(EditedItem);
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not save changes: {ex.Message}", NotificationType.Error);
            return false;
        }

        notificationService.AddNotification($"Clothing Item \"{EditedItem.Name}\" Updated!",
            NotificationType.Success);
        UpdateActionDialogState(EditedItem.Id, ActionType.Edit, false);
        EditedItem = new EditedClothingItemDTO();
        EditingImages = new List<ClothingItemImageDTO>();
        await FetchItemAndUpdate();
        return true;
    }

    /// <summary>
    /// Close the edit dialog without saving. The draft is discarded.
    /// </summary>
    public void CancelEdit(int itemId)
    {
        EditedItem = new EditedClothingItemDTO();
        EditingImages = new List<ClothingItemImageDTO>();
        UpdateActionDialogState(itemId, ActionType.Edit, false);
    }

    /// <summary>
    /// Upload additional images to the item being edited, up to 5 in
    /// total. Images apply immediately — they are not part of the edit
    /// draft, so they stay even if the edit is cancelled.
    /// </summary>
    public async Task UploadAdditionalImages(InputFileChangeEventArgs e)
    {
        try
        {
            var remaining = ProjectConstants.MaxImagesPerItem - EditingImages.Count;
            if (remaining <= 0)
            {
                notificationService.AddNotification(
                    $"This item already has the maximum of {ProjectConstants.MaxImagesPerItem} images.",
                    NotificationType.Warning);
                return;
            }

            // 5MB default max file size
            var maxFileSize = configuration["WM_MAX_IMAGE_UPLOAD_SIZE_IN_MB"];
            int maxFileSizeNum = maxFileSize == null
                ? ProjectConstants.MaxImageSizeInMBFallback
                : Convert.ToInt32(maxFileSize);

            maxFileSizeNum *= 1024 * 1024; // int to megabytes

            var base64s = new List<string>();
            foreach (var file in e.GetMultipleFiles(remaining))
            {
                using var img = new MemoryStream();
                await file.OpenReadStream(maxAllowedSize: maxFileSizeNum).CopyToAsync(img);
                var base64 = Convert.ToBase64String(img.ToArray());

                if (base64 == string.Empty)
                {
                    // If the image is too large it become an empty string. This is an edgecase but I can't remember how to reproduce it.
                    notificationService.AddNotification("Image size too large, try again.", NotificationType.Warning);
                    continue;
                }

                base64s.Add(base64);
            }

            if (base64s.Count == 0)
            {
                return;
            }

            await apiService.AddImagesToItemAsync(EditedItem.Id, base64s);
            await FetchItemAndUpdate();
            RefreshEditingImages();
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Error uploading image: {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Make one of the item's images the primary shown in list views.
    /// </summary>
    public async Task SetPrimaryImageAsync(Guid imageGuid)
    {
        try
        {
            await apiService.SetPrimaryImageAsync(EditedItem.Id, imageGuid);
            await FetchItemAndUpdate();
            RefreshEditingImages();
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not set primary image: {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Open the delete confirmation for one of the item's images.
    /// </summary>
    public void RequestDeleteImage(Guid imageGuid)
    {
        PendingDeleteImageGuid = imageGuid;
        ShowDeleteImageDialog = true;
    }

    /// <summary>
    /// Close the image delete confirmation without deleting anything.
    /// </summary>
    public void CancelDeleteImage()
    {
        PendingDeleteImageGuid = null;
        ShowDeleteImageDialog = false;
    }

    /// <summary>
    /// Delete the image awaiting confirmation. Only that image's file
    /// is moved to deleted storage; the item and its other images stay.
    /// </summary>
    public async Task ConfirmDeleteImageAsync()
    {
        if (PendingDeleteImageGuid == null)
        {
            return;
        }

        try
        {
            await apiService.DeleteImageAsync(EditedItem.Id, PendingDeleteImageGuid.Value);
            PendingDeleteImageGuid = null;
            ShowDeleteImageDialog = false;
            await FetchItemAndUpdate();
            RefreshEditingImages();
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not delete image: {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Re-copy the edited item's images from the refreshed wardrobe
    /// list after an image action changed them server-side.
    /// </summary>
    private void RefreshEditingImages()
    {
        var item = ClothingItems?.FirstOrDefault(i => i.Id == EditedItem.Id);
        if (item != null)
        {
            EditingImages = new List<ClothingItemImageDTO>(item.Images);
        }
    }

    /// <summary>
    /// Downloads the wardrobe export for the currently filtered set:
    /// the season filter applies, no filter means everything. Returns
    /// the file to save, or null (with an error notification) when the
    /// export failed. The actual save is the page's job — view models
    /// have no browser download API.
    /// </summary>
    public async Task<ExportDownload?> ExportWardrobeAsync(string format)
    {
        IsExporting = true;
        try
        {
            var bytes = await apiService.GetWardrobeExportAsync(
                format, SeasonFilter == Season.None ? null : SeasonFilter);
            var isCsv = format.Equals("csv", StringComparison.OrdinalIgnoreCase);
            var download = new ExportDownload(
                bytes,
                $"wardrobe-export-{DateTime.UtcNow:yyyy-MM-dd}.{(isCsv ? "csv" : "zip")}",
                isCsv ? "text/csv" : "application/zip");
            notificationService.AddNotification("Wardrobe export downloaded.", NotificationType.Success);
            return download;
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not export wardrobe: {ex.Message}", NotificationType.Error);
            return null;
        }
        finally
        {
            IsExporting = false;
        }
    }

    public void UpdateActionDialogState(int itemId, ActionType actionType, bool value)
    {
        if (ActionDialogStates.TryGetValue(itemId, out ShowActionDialog? actionDialog))
        {
            switch (actionType)
            {
                case ActionType.Delete:
                    actionDialog.ShowDelete = value;
                    break;
                case ActionType.Edit:
                    actionDialog.ShowEdit = value;
                    break;
                default:
                    notificationService.AddNotification("Action type not recognized!", NotificationType.Warning);
                    break;
            }
        }
        else
        {
            notificationService.AddNotification("Cannot change dialog state for not existing item!",
                NotificationType.Error);
        }
    }

    public bool GetActionStateSafely(int itemId, ActionType actionType)
    {
        if (ActionDialogStates.TryGetValue(itemId, out ShowActionDialog? actionDialog))
        {
            switch (actionType)
            {
                case ActionType.Delete:
                    return actionDialog.ShowDelete;

                case ActionType.Edit:
                    return actionDialog.ShowEdit;
                default:
                    notificationService.AddNotification("Action type not recognized!", NotificationType.Warning);
                    break;
            }
        }

        return false;
    }
}

public record ShowActionDialog
{
    public bool ShowDelete = false;
    public bool ShowEdit = false;
}

/// <summary>
/// A file the page should save to the user's device.
/// </summary>
public record ExportDownload(byte[] Content, string FileName, string ContentType);

public enum ActionType
{
    Delete,
    Edit,
}
