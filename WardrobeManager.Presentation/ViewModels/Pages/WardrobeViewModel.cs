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
            ImageBase64 = null // only set when the user replaces the image
        };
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
        await FetchItemAndUpdate();
        return true;
    }

    /// <summary>
    /// Close the edit dialog without saving. The draft is discarded.
    /// </summary>
    public void CancelEdit(int itemId)
    {
        EditedItem = new EditedClothingItemDTO();
        UpdateActionDialogState(itemId, ActionType.Edit, false);
    }

    /// <summary>
    /// Replace the image for the item being edited. Mirrors the upload
    /// handling on the Add page: 5MB default max file size.
    /// </summary>
    public async Task UploadEditImage(InputFileChangeEventArgs e)
    {
        try
        {
            var img = new MemoryStream();

            var maxFileSize = configuration["WM_MAX_IMAGE_UPLOAD_SIZE_IN_MB"];
            int maxFileSizeNum = maxFileSize == null
                ? ProjectConstants.MaxImageSizeInMBFallback
                : Convert.ToInt32(maxFileSize);

            maxFileSizeNum *= 1024 * 1024; // int to megabytes

            await e.File.OpenReadStream(maxAllowedSize: maxFileSizeNum).CopyToAsync(img);

            EditedItem.ImageBase64 = Convert.ToBase64String(img.ToArray());

            if (EditedItem.ImageBase64 == string.Empty)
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
    /// Retake the replacement photo while editing: clears the
    /// newly captured image so the form shows the current image again.
    /// All other draft fields are left untouched; a null ImageBase64
    /// means "keep the current image".
    /// </summary>
    public void RetakeEditPhoto()
    {
        EditedItem.ImageBase64 = null;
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

public enum ActionType
{
    Delete,
    Edit,
}
