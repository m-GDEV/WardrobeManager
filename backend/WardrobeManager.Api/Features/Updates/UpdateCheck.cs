using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Updates;

public record Release(string Version, string Page);

/// <summary>
/// Asks GitHub which release is the newest, once when the server starts and again when the user turns the setting on.
/// GitHub only sees the server's address and the name of this project. Without an answer, nothing happens.
/// </summary>
public sealed class UpdateCheck(IServiceScopeFactory scopes, IHttpClientFactory clients, ILogger<UpdateCheck> logger) : BackgroundService
{
    public const string Client = "GitHub";
    public const string DefaultAddress = "https://api.github.com/repos/m-GDEV/WardrobeManager/releases/latest";

    public static readonly Version Current = Normal(Assembly.GetExecutingAssembly().GetName().Version!);

    private readonly SemaphoreSlim _asked = new(1);
    private volatile Release? _newer;

    /// <summary>Only when it's newer than this server.</summary>
    public Release? Newer => _newer;

    public void AskAgain() => _asked.Release();

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        while (true)
        {
            await _asked.WaitAsync(stop);
            try
            {
                if (await IsWantedAsync(stop)) _newer = await AskAsync(stop);
            }
            catch (Exception problem) when (!stop.IsCancellationRequested)
            {
                // Often there is simply no connection, so this isn't worth a warning.
                logger.LogInformation("Couldn't check for updates: {Reason}", problem.Message);
            }
        }
    }

    private async Task<bool> IsWantedAsync(CancellationToken stop)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDb>().Users.AnyAsync(u => u.ChecksForUpdates, stop);
    }

    private async Task<Release?> AskAsync(CancellationToken stop)
    {
        using var client = clients.CreateClient(Client);
        var latest = await client.GetFromJsonAsync<GitHubRelease>("", stop);
        // The app shows this as a link, so it has to be a page on GitHub.
        return latest is not null && Version.TryParse(latest.Tag.TrimStart('v'), out var version) && Normal(version) > Current
            && latest.Page.StartsWith("https://github.com/", StringComparison.Ordinal)
            ? new Release(Normal(version).ToString(), latest.Page)
            : null;
    }

    // Otherwise 1.0 would be older than 1.0.0.
    private static Version Normal(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));

    private sealed record GitHubRelease([property: JsonPropertyName("tag_name")] string Tag, [property: JsonPropertyName("html_url")] string Page);
}
