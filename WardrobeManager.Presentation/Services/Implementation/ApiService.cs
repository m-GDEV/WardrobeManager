#region

using System.Net.Http.Json;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Models;

#endregion

namespace WardrobeManager.Presentation.Services.Implementation;

public class ApiService : IAsyncDisposable, IApiService
{
    private readonly string _apiEndpoint;
    private readonly HttpClient _httpClient;

    public ApiService(string apiEndpoint, IHttpClientFactory factory)
    {
        _apiEndpoint = apiEndpoint;
        _httpClient = factory.CreateClient("Auth");
    }

    #region Clothing

    public async Task<List<ClothingItemDTO>> GetAllClothingItemsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<ClothingItemDTO>>("/clothing") ?? [];
    }

    public async Task AddNewClothingItemAsync(NewClothingItemDTO newNewClothingItem)
    {
        var response = await _httpClient.PostAsJsonAsync<NewClothingItemDTO>("/clothing/add", newNewClothingItem);
        response.EnsureSuccessStatusCode();
    }

    public async Task EditClothingItemAsync(EditedClothingItemDTO editedClothingItem)
    {
        var response = await _httpClient.PostAsJsonAsync<EditedClothingItemDTO>("/clothing/edit", editedClothingItem);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteClothingItemAsync(int itemId)
    {
        var response = await _httpClient.PostAsJsonAsync<int>("/clothing/delete", itemId);
        response.EnsureSuccessStatusCode();
    }

    public async Task<List<ClothingItemDTO>> GetDeletedClothingItemsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<ClothingItemDTO>>("/clothing/deleted") ?? [];
    }

    public async Task RestoreClothingItemAsync(int itemId)
    {
        var response = await _httpClient.PostAsJsonAsync<int>("/clothing/restore", itemId);
        response.EnsureSuccessStatusCode();
    }

    public async Task PurgeClothingItemAsync(int itemId)
    {
        var response = await _httpClient.PostAsJsonAsync<int>("/clothing/purge", itemId);
        response.EnsureSuccessStatusCode();
    }

    public async Task AddImagesToItemAsync(int itemId, List<string> imageBase64s)
    {
        var response = await _httpClient.PostAsJsonAsync<AddImagesDTO>("/clothing/add-images",
            new AddImagesDTO { ItemId = itemId, ImageBase64s = imageBase64s });
        response.EnsureSuccessStatusCode();
    }

    public async Task SetPrimaryImageAsync(int itemId, Guid imageGuid)
    {
        var response = await _httpClient.PostAsJsonAsync<SetPrimaryImageDTO>("/clothing/set-primary-image",
            new SetPrimaryImageDTO { ItemId = itemId, ImageGuid = imageGuid });
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteImageAsync(int itemId, Guid imageGuid)
    {
        var response = await _httpClient.PostAsJsonAsync<DeleteImageDTO>("/clothing/delete-image",
            new DeleteImageDTO { ItemId = itemId, ImageGuid = imageGuid });
        response.EnsureSuccessStatusCode();
    }

    public async Task<byte[]> GetWardrobeExportAsync(string format, Season? season)
    {
        var url = $"/clothing/export?format={Uri.EscapeDataString(format)}";
        if (season != null)
        {
            url += $"&season={season}";
        }

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }

    #endregion

    #region Misc

    public async Task<bool> CheckApiConnection()
    {
        // Probably not the best way since this would require wrapping each method in a try/catch but it works for now
        try
        {
            HttpResponseMessage con = await _httpClient.GetAsync("/ping");
            return con.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<HttpResponseMessage> AddLog(LogDTO log)
    {
        HttpResponseMessage con = await _httpClient.PostAsJsonAsync("/add-log", log);
        return con;
    }

    public async Task<List<LogDTO>> GetExceptionLogsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<LogDTO>>("/logs/exceptions") ?? [];
    }

    #endregion

    #region Onboarding

    public async Task<bool> DoesAdminUserExist()
    {
        var res = await _httpClient.GetAsync("/does-admin-user-exist");
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<bool>();
    }

    public async Task<Result<string>> CreateAdminUserIfMissing(AuthenticationCredentialsModel credentials)
    {
        var res = await _httpClient.PostAsJsonAsync("/create-admin-user-if-missing", credentials);

        // Not ensuring success status code cus this could fail and it would be not a big deal
        // For some reason its saying the string might be null. The endpoint is currently setup to return a string so I'm throwing an exception if it doesn't
        var content = await res.Content.ReadAsStringAsync();

        // When returning the "Created" http code nothing is returned in body
        if (content == string.Empty)
        {
            content = "Admin user created!";
        }
        
        return new Result<string>(content, res.IsSuccessStatusCode, content);
    }

    #endregion

    public async ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
    }
}