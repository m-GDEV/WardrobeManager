using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WardrobeManager.Api.Features.Versions;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Tests.Integration;

public class VersionTests
{
    private readonly TestServer _server = new();

    [TearDown]
    public async Task StopServer() => await _server.DisposeAsync();

    [TestCase(ApiVersion.Current)]
    [TestCase(ApiVersion.OldestSupported)]
    [TestCase(null)]
    public async Task AnAppThatFitsIsLetIn(int? version) =>
        Assert.That((await SendAsync("/api/setup", version?.ToString())).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [TestCase(ApiVersion.OldestSupported - 1, "Update the app")]
    [TestCase(ApiVersion.Current + 1, "Update the server")]
    public async Task AnAppThatDoesNotFitIsRefusedAndToldWhatToUpdate(int version, string advice)
    {
        var response = await SendAsync("/api/setup", version.ToString());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UpgradeRequired));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(problem.GetProperty("detail").GetString(), Does.Contain(advice));
        Assert.That(problem.GetProperty("current").GetInt32(), Is.EqualTo(ApiVersion.Current));
        Assert.That(problem.GetProperty("oldestSupported").GetInt32(), Is.EqualTo(ApiVersion.OldestSupported));
    }

    [Test]
    public async Task ARefusedAppChangesNothing()
    {
        var client = _server.CreateClient();
        client.DefaultRequestHeaders.Add(ApiVersion.Header, (ApiVersion.Current + 1).ToString());
        Assert.That((await client.PostAsJsonAsync("/api/setup", TestServer.Account())).StatusCode, Is.EqualTo(HttpStatusCode.UpgradeRequired));

        Assert.That(await _server.CreateClient().GetStringAsync("/api/setup"), Is.EqualTo("""{"isNeeded":true}"""));
    }

    [Test]
    public async Task AVersionThatIsNotANumberIsRefused() =>
        Assert.That((await SendAsync("/api/setup", "new")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

    [Test]
    public async Task EveryAppCanAskForTheVersion()
    {
        var response = await SendAsync("/api/version", "9999");

        Assert.That(await response.Content.ReadFromJsonAsync<ServerVersion>(),
            Is.EqualTo(new ServerVersion(ApiVersion.Current, ApiVersion.OldestSupported)));
    }

    [Test]
    public void TheVersionsMakeSense() => Assert.That(ApiVersion.OldestSupported, Is.InRange(1, ApiVersion.Current));

    private Task<HttpResponseMessage> SendAsync(string address, string? version)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (version is not null) request.Headers.Add(ApiVersion.Header, version);
        return _server.CreateClient().SendAsync(request);
    }
}
