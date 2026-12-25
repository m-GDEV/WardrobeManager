using System.Net;
using System.Net.Http.Json;
using System.Text;
using WardrobeManager.Api.Features.Account;
using WardrobeManager.Api.Features.Updates;

namespace WardrobeManager.Api.Tests.Integration;

public class UpdateTests
{
    private const string Page = "https://github.com/m-GDEV/WardrobeManager/releases/tag/v99.0";

    private static HttpResponseMessage Release(string tag, string page = Page) =>
        new(HttpStatusCode.OK) { Content = new StringContent($$"""{"tag_name":"{{tag}}","html_url":"{{page}}","draft":false}""", Encoding.UTF8, "application/json") };

    /// <summary>A new server has no account yet, so its setting only counts after a restart or a change.</summary>
    private static async Task<(TestServer Server, HttpClient Client)> StartAsync(Func<HttpResponseMessage> gitHub)
    {
        var server = new TestServer { GitHub = gitHub };
        var client = await server.SetUpAndLogInAsync();
        await SetAsync(client, true);
        return (server, client);
    }

    private static async Task<Me> SetAsync(HttpClient client, bool isOn)
    {
        var response = await client.PutAsJsonAsync("/api/me/updates", new { checkForUpdates = isOn });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Me>())!;
    }

    private static async Task<ServerUpdate> GetAsync(HttpClient client) => (await client.GetFromJsonAsync<ServerUpdate>("/api/updates"))!;

    [Test]
    public async Task SaysWhenThereIsANewerRelease()
    {
        var (server, client) = await StartAsync(() => Release("v99.0"));
        Assert.That(() => GetAsync(client).Result.Newer, Is.EqualTo(new Release("99.0.0", Page)).After(5000, 20));
        Assert.That((await GetAsync(client)).Version, Does.Match(@"^\d+\.\d+\.\d+$"));

        Assert.That((await SetAsync(client, false)).ChecksForUpdates, Is.False);
        Assert.That((await GetAsync(client)).Newer, Is.Null);

        // The setting also counts for the next start.
        await server.StopAsync();
        await using var restarted = new TestServer(server.DataFolder) { GitHub = () => Release("v99.0") };
        using var again = restarted.CreateClient();
        await TestServer.LogInAsync(again, useCookie: true);
        await Task.Delay(300);
        Assert.That(restarted.GitHubRequests, Is.Zero);
    }

    [Test]
    public async Task ChecksWhenItStarts()
    {
        var server = new TestServer();
        (await server.SetUpAndLogInAsync()).Dispose();
        await server.StopAsync();
        await using var restarted = new TestServer(server.DataFolder) { GitHub = () => Release("99.1.2") };
        using var client = restarted.CreateClient();
        await TestServer.LogInAsync(client, useCookie: true);
        Assert.That(() => GetAsync(client).Result.Newer?.Version, Is.EqualTo("99.1.2").After(5000, 20));
    }

    private static readonly Func<HttpResponseMessage>[] NoUpdate =
    [
        () => Release("v0.1.6"),
        () => Release("nightly"),
        () => Release("v99.0", "https://example.com/not-github"),
        () => new HttpResponseMessage(HttpStatusCode.NotFound),
        () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") },
        () => throw new HttpRequestException("No connection"),
    ];

    [TestCaseSource(nameof(NoUpdate))]
    public async Task OtherwiseNothingHappens(Func<HttpResponseMessage> gitHub)
    {
        var (server, client) = await StartAsync(gitHub);
        await using var _ = server;
        Assert.That(() => server.GitHubRequests, Is.GreaterThan(0).After(5000, 20));
        // It still answers the next time, so the check itself didn't stop.
        server.GitHub = () => Release("v99.0");
        Assert.That((await GetAsync(client)).Newer, Is.Null);
        await SetAsync(client, true);
        Assert.That(() => GetAsync(client).Result.Newer, Is.Not.Null.After(5000, 20));
        Assert.That(await client.GetStringAsync("/api/problems"), Is.EqualTo("[]"), "Being offline is normal.");
    }
}
