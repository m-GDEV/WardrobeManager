using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace WardrobeManager.Api.Tests.Integration;

public record Tokens(string AccessToken, string RefreshToken);

/// <summary>The real server with its own empty data folder and a clock the test can move.</summary>
public sealed class TestServer(string? dataFolder = null) : WebApplicationFactory<Program>
{
    public const string Email = "sam@example.com";
    public const string Password = "correct horse battery";

    public string DataFolder { get; } = dataFolder ?? Directory.CreateTempSubdirectory("wardrobe-test-").FullName;
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DataFolder", DataFolder);
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    public static object Account(string name = "Sam", string email = Email, string password = Password) => new { name, email, password };

    public async Task<HttpClient> SetUpAsync()
    {
        var client = CreateClient();
        (await client.PostAsJsonAsync("/api/setup", Account())).EnsureSuccessStatusCode();
        return client;
    }

    public static Task<HttpResponseMessage> LogInAsync(HttpClient client, bool useCookie, string password = Password, string email = Email) =>
        client.PostAsJsonAsync("/api/login", new { email, password, useCookie });

    public static async Task<Tokens> GetTokensAsync(HttpClient client)
    {
        var response = await LogInAsync(client, useCookie: false);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Tokens>())!;
    }

    public static Task<HttpResponseMessage> GetMeAsync(HttpClient client, string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        if (accessToken is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }

    /// <summary>Stops the server but keeps its data, like a restart.</summary>
    public async Task StopAsync() => await base.DisposeAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        Directory.Delete(DataFolder, recursive: true);
    }
}
