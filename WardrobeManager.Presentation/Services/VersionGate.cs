using System.Net.Http.Json;
using WardrobeManager.Shared;

namespace WardrobeManager.Presentation.Services;

public sealed record VersionCheckResult(bool Mismatched, string? ServerVersion);

public static class VersionGate
{
    public static async Task<VersionCheckResult> CheckAsync(HttpClient client)
    {
        try
        {
            string? serverVersion = await client.GetFromJsonAsync<string>("/version");
            return new VersionCheckResult(!AppVersion.Matches(AppVersion.Current, serverVersion), serverVersion);
        }
        catch (Exception ex)
        {
            // The server could not be reached, so its version is unknown.
            // That is not a mismatch: the app loads and fails the way it
            // already does when the API is down.
            Console.WriteLine($"Version check failed, server version unknown: {ex.Message}");
            return new VersionCheckResult(false, null);
        }
    }
}
