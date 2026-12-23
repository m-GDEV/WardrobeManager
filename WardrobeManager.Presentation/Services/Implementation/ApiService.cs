#region

using System.Net;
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

    /// <summary>
    /// Sends an HTTP request and returns null when the API cannot be reached
    /// (for example the backend is offline), instead of letting the
    /// HttpRequestException crash the caller. HTTP error responses are still
    /// returned so callers can handle them as before.
    /// </summary>
    private async Task<HttpResponseMessage?> TrySendAsync(Func<Task<HttpResponseMessage>> sendRequest)
    {
        try
        {
            return await sendRequest();
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    #region Clothing

    public async Task<List<ClothingItemDTO>> GetAllClothingItemsAsync()
    {
        using var response = await TrySendAsync(() => _httpClient.GetAsync("/clothing"));
        if (response is null)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ClothingItemDTO>>() ?? [];
    }

    public async Task AddNewClothingItemAsync(NewClothingItemDTO newNewClothingItem)
    {
        using var response = await TrySendAsync(() =>
            _httpClient.PostAsJsonAsync<NewClothingItemDTO>("/clothing/add", newNewClothingItem));
        response?.EnsureSuccessStatusCode();
    }

    public async Task EditClothingItemAsync(EditedClothingItemDTO editedClothingItem)
    {
        using var response = await TrySendAsync(() =>
            _httpClient.PostAsJsonAsync<EditedClothingItemDTO>("/clothing/edit", editedClothingItem));
        response?.EnsureSuccessStatusCode();
    }

    public async Task DeleteClothingItemAsync(int itemId)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<int>("/clothing/delete", itemId));
        response?.EnsureSuccessStatusCode();
    }

    public async Task<List<ClothingItemDTO>> GetDeletedClothingItemsAsync()
    {
        using var response = await TrySendAsync(() => _httpClient.GetAsync("/clothing/deleted"));
        if (response is null)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ClothingItemDTO>>() ?? [];
    }

    public async Task RestoreClothingItemAsync(int itemId)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<int>("/clothing/restore", itemId));
        response?.EnsureSuccessStatusCode();
    }

    public async Task PurgeClothingItemAsync(int itemId)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<int>("/clothing/purge", itemId));
        response?.EnsureSuccessStatusCode();
    }

    public async Task AddImagesToItemAsync(int itemId, List<string> imageBase64s)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<AddImagesDTO>("/clothing/add-images",
            new AddImagesDTO { ItemId = itemId, ImageBase64s = imageBase64s }));
        response?.EnsureSuccessStatusCode();
    }

    public async Task SetPrimaryImageAsync(int itemId, Guid imageGuid)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<SetPrimaryImageDTO>("/clothing/set-primary-image",
            new SetPrimaryImageDTO { ItemId = itemId, ImageGuid = imageGuid }));
        response?.EnsureSuccessStatusCode();
    }

    public async Task DeleteImageAsync(int itemId, Guid imageGuid)
    {
        using var response = await TrySendAsync(() => _httpClient.PostAsJsonAsync<DeleteImageDTO>("/clothing/delete-image",
            new DeleteImageDTO { ItemId = itemId, ImageGuid = imageGuid }));
        response?.EnsureSuccessStatusCode();
    }

    public async Task<byte[]> GetWardrobeExportAsync(string format, Season? season)
    {
        var url = $"/clothing/export?format={Uri.EscapeDataString(format)}";
        if (season != null)
        {
            url += $"&season={season}";
        }

        using var response = await TrySendAsync(() => _httpClient.GetAsync(url));
        if (response is null)
        {
            return [];
        }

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
        var con = await TrySendAsync(() => _httpClient.PostAsJsonAsync("/add-log", log));
        return con ?? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
    }

    public async Task<List<LogDTO>> GetExceptionLogsAsync()
    {
        using var response = await TrySendAsync(() => _httpClient.GetAsync("/logs/exceptions"));
        if (response is null)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<LogDTO>>() ?? [];
    }

    #endregion

    #region Onboarding

    public async Task<bool> DoesAdminUserExist()
    {
        using var res = await TrySendAsync(() => _httpClient.GetAsync("/does-admin-user-exist"));
        if (res is null)
        {
            return false;
        }

        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<bool>();
    }

    public async Task<Result<string>> CreateAdminUserIfMissing(AuthenticationCredentialsModel credentials)
    {
        using var res = await TrySendAsync(() => _httpClient.PostAsJsonAsync("/create-admin-user-if-missing", credentials));
        if (res is null)
        {
            const string unreachable = "Unable to reach the server.";
            return new Result<string>(unreachable, false, unreachable);
        }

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