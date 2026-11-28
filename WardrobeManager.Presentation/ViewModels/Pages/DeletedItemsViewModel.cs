using Blazing.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Presentation.ViewModels.Pages;

/// <summary>
/// TS-021: items the user soft-deleted, with Restore and Delete forever
/// actions. Only one purge confirmation is open at a time, tracked by
/// item id — no per-item dialog-state dictionary to keep in sync.
/// </summary>
[ViewModelDefinition(Lifetime = ServiceLifetime.Scoped)]
public partial class DeletedItemsViewModel(
    IApiService apiService,
    INotificationService notificationService
)
    : ViewModelBase
{
    [ObservableProperty] private List<ClothingItemDTO>? _deletedItems;

    // The item whose "Delete forever" confirmation dialog is open, if any.
    [ObservableProperty] private int? _itemPendingPurge;

    public override async Task OnInitializedAsync()
    {
        await FetchDeletedItems();
    }

    public async Task FetchDeletedItems()
    {
        DeletedItems = await apiService.GetDeletedClothingItemsAsync();
    }

    public async Task RestoreItem(int itemId)
    {
        try
        {
            await apiService.RestoreClothingItemAsync(itemId);
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not restore item: {ex.Message}", NotificationType.Error);
            return;
        }

        var item = DeletedItems?.FirstOrDefault(i => i.Id == itemId);
        notificationService.AddNotification(
            item != null ? $"Clothing Item \"{item.Name}\" Restored!" : "Clothing Item Restored!",
            NotificationType.Success);
        await FetchDeletedItems();
    }

    public void RequestPurge(int itemId)
    {
        ItemPendingPurge = itemId;
    }

    public void CancelPurge()
    {
        ItemPendingPurge = null;
    }

    public async Task ConfirmPurge(int itemId)
    {
        try
        {
            await apiService.PurgeClothingItemAsync(itemId);
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not delete item: {ex.Message}", NotificationType.Error);
            return;
        }

        ItemPendingPurge = null;
        notificationService.AddNotification("Clothing Item permanently deleted.", NotificationType.Success);
        await FetchDeletedItems();
    }
}
