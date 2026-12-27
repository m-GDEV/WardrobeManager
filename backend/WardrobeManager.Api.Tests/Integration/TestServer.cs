using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using WardrobeManager.Api.Features.Photos;
using WardrobeManager.Api.Features.Updates;

namespace WardrobeManager.Api.Tests.Integration;

public record Tokens(string AccessToken, string RefreshToken);

/// <summary>The real server with its own empty data folder and a clock the test can move.</summary>
public sealed class TestServer(string? dataFolder = null) : WebApplicationFactory<Program>
{
    public const string Email = "sam@example.com";
    public const string Password = "correct horse battery";

    /// <summary>Reads what the server sends, which writes choices as text.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    public string DataFolder { get; } = dataFolder ?? Directory.CreateTempSubdirectory("wardrobe-test-").FullName;
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    /// <summary>What GitHub answers when the server asks for a newer release. Tests never ask the real one.</summary>
    public Func<HttpResponseMessage> GitHub { get; set; } = () => new HttpResponseMessage(HttpStatusCode.NotFound);

    public int GitHubRequests { get; private set; }

    private sealed class FakeGitHub(TestServer server) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            server.GitHubRequests++;
            return Task.FromResult(server.GitHub());
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DataFolder", DataFolder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient(UpdateCheck.Client).ConfigurePrimaryHttpMessageHandler(() => new FakeGitHub(this));
        });
    }

    public static object Account(string name = "Sam", string email = Email, string password = Password) => new { name, email, password };

    public async Task<HttpClient> SetUpAsync()
    {
        var client = CreateClient();
        (await client.PostAsJsonAsync("/api/setup", Account())).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>An account, logged in with a cookie.</summary>
    public async Task<HttpClient> SetUpAndLogInAsync()
    {
        var client = await SetUpAsync();
        (await LogInAsync(client, useCookie: true)).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Adds an item with a small photo.</summary>
    public static async Task<UploadedPhoto> UploadAsync(HttpClient client, Guid? uploadId = null, string file = "transparent.png", bool isConsidering = false)
    {
        using var body = new ByteArrayContent(await File.ReadAllBytesAsync(TestFiles.PathTo($"Photos/{file}")));
        body.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var response = await client.PutAsync($"/api/uploads/{uploadId ?? Guid.NewGuid()}?allowDuplicate=true&isConsidering={isConsidering}", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadedPhoto>())!;
    }

    /// <summary>What the server says is wrong, by field.</summary>
    public static async Task<string> GetProblemFieldAsync(HttpResponseMessage response)
    {
        Assert.That((int)response.StatusCode, Is.EqualTo(400), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>())!.Errors.Keys.Single();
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
