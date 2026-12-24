using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Tests.Integration;

public class SetUpTests
{
    private TestServer _server = null!;

    [SetUp]
    public void StartServer() => _server = new TestServer();

    [TearDown]
    public async Task StopServer() => await _server.DisposeAsync();

    [Test]
    public async Task SetupIsNeededOnlyUntilTheAccountExists()
    {
        var client = _server.CreateClient();
        Assert.That(await client.GetStringAsync("/api/setup"), Is.EqualTo("""{"isNeeded":true}"""));

        await _server.SetUpAsync();

        Assert.That(await client.GetStringAsync("/api/setup"), Is.EqualTo("""{"isNeeded":false}"""));
    }

    [Test]
    public async Task ASecondSetupIsRefusedAndChangesNothing()
    {
        var client = await _server.SetUpAsync();

        var second = await client.PostAsJsonAsync("/api/setup", TestServer.Account(email: "other@example.com", password: "another password"));

        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await TestServer.LogInAsync(client, useCookie: false)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await CountUsersAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task ManySetupsAtTheSameMomentCreateOneAccount()
    {
        var client = _server.CreateClient();

        var answers = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => client.PostAsJsonAsync("/api/setup", TestServer.Account(email: $"user{i}@example.com"))));

        Assert.That(answers.Count(a => a.StatusCode == HttpStatusCode.NoContent), Is.EqualTo(1));
        Assert.That(answers.Count(a => a.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(7));
        Assert.That(await CountUsersAsync(), Is.EqualTo(1));
    }

    [TestCase("", TestServer.Email, TestServer.Password)]
    [TestCase("   ", TestServer.Email, TestServer.Password)]
    [TestCase("Sam", "not an email", TestServer.Password)]
    [TestCase("Sam", TestServer.Email, "short")]
    [TestCase("Sam", TestServer.Email, null)]
    public async Task BadInputIsRefused(string name, string email, string? password)
    {
        var response = await _server.CreateClient().PostAsJsonAsync("/api/setup", new { name, email, password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await CountUsersAsync(), Is.Zero);
    }

    [Test]
    public async Task ANameThatIsTooLongIsRefused()
    {
        var response = await _server.CreateClient().PostAsJsonAsync("/api/setup", TestServer.Account(name: new string('a', 101)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("/register")]
    [TestCase("/api/register")]
    public async Task ThereIsNoWayToSignUp(string address)
    {
        var client = await _server.SetUpAsync();

        var response = await client.PostAsJsonAsync(address, new { email = "other@example.com", password = "another password" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private async Task<int> CountUsersAsync()
    {
        await using var scope = _server.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDb>().Users.CountAsync();
    }
}
