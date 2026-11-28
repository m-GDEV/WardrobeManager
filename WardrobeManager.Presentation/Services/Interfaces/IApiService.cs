#region

using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Models;

#endregion

namespace WardrobeManager.Presentation.Services.Interfaces;
public interface IApiService
{
    ValueTask DisposeAsync();
    
    // Clothing
    Task<List<ClothingItemDTO>> GetAllClothingItemsAsync();
    Task AddNewClothingItemAsync(NewClothingItemDTO newNewClothingItem);
    Task EditClothingItemAsync(EditedClothingItemDTO editedClothingItem);
    Task DeleteClothingItemAsync( int itemId);

    Task<List<ClothingItemDTO>> GetDeletedClothingItemsAsync();
    Task RestoreClothingItemAsync(int itemId);
    Task PurgeClothingItemAsync(int itemId);
    Task AddImagesToItemAsync(int itemId, List<string> imageBase64s);
    Task SetPrimaryImageAsync(int itemId, Guid imageGuid);
    Task DeleteImageAsync(int itemId, Guid imageGuid);
    
    // Misc 
    Task<bool> CheckApiConnection();
    Task<HttpResponseMessage> AddLog(LogDTO log);
    
    // Onboarding
    Task<bool> DoesAdminUserExist();
    
    /// <summary>
    /// Creates an admin user if one doesn't exist (used for onboarding) 
    /// </summary>
    /// <param name="credentials">Onboarding user credentials</param>
    /// <returns>Result: string: text description</returns>
    Task<Result<string>> CreateAdminUserIfMissing(AuthenticationCredentialsModel credentials);
}
