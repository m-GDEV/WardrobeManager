using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Tests.Integration;

public class LogInTests
{
    private TestServer _server = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task StartServer()
    {
        _server = new TestServer();
        _client = await _server.SetUpAsync();
    }

    [TearDown]
    public async Task StopServer()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    [Test]
    public async Task WithoutALoginNothingIsShown() =>
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

    [Test]
    public async Task OnlyWhatTheAppNeedsIsReturned()
    {
        var tokens = await TestServer.GetTokensAsync(_client);

        var me = await (await TestServer.GetMeAsync(_client, tokens.AccessToken)).Content.ReadAsStringAsync();

        Assert.That(me, Is.EqualTo("""{"name":"Sam","email":"sam@example.com","removeBackgroundsByDefault":false,"checksForUpdates":true,"hasSeenTutorial":false}"""));
    }

    [TestCase(TestServer.Email, "wrong password")]
    [TestCase("nobody@example.com", TestServer.Password)]
    public async Task AWrongPasswordAndAnUnknownEmailGetTheSameAnswer(string email, string password)
    {
        var response = await TestServer.LogInAsync(_client, useCookie: true, password, email);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("The email or password is wrong."));
        Assert.That(response.Headers.Contains("Set-Cookie"), Is.False);
    }

    [Test]
    public async Task GuessingPasswordsGetsBlocked()
    {
        for (var i = 0; i < 5; i++) await TestServer.LogInAsync(_client, useCookie: false, "wrong password");

        var response = await TestServer.LogInAsync(_client, useCookie: false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task TheCookieLasts14DaysAndIsExtendedByUse()
    {
        var response = await TestServer.LogInAsync(_client, useCookie: true);
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.Contain("httponly").And.Contain("samesite=lax").And.Contain("expires="));

        _server.Clock.Advance(TimeSpan.FromDays(10));
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _server.Clock.Advance(TimeSpan.FromDays(10));
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _server.Clock.Advance(TimeSpan.FromDays(15));
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task LoggingOutEndsTheCookieLogin()
    {
        await TestServer.LogInAsync(_client, useCookie: true);

        await _client.PostAsync("/api/logout", null);

        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ThePhoneRenewsItsLoginFor90DaysAtATime()
    {
        var tokens = await TestServer.GetTokensAsync(_client);
        _server.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.That((await TestServer.GetMeAsync(_client, tokens.AccessToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        for (var i = 0; i < 2; i++)
        {
            _server.Clock.Advance(TimeSpan.FromDays(80));
            var renewed = await RefreshAsync(tokens.RefreshToken);
            Assert.That(renewed.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            tokens = (await renewed.Content.ReadFromJsonAsync<Tokens>())!;
            Assert.That((await TestServer.GetMeAsync(_client, tokens.AccessToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        _server.Clock.Advance(TimeSpan.FromDays(91));
        Assert.That((await RefreshAsync(tokens.RefreshToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ANewPasswordEndsThePhoneLogin()
    {
        var tokens = await TestServer.GetTokensAsync(_client);
        await using (var scope = _server.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = await users.FindByEmailAsync(TestServer.Email);
            await users.ChangePasswordAsync(user!, TestServer.Password, "a brand new password");
        }

        Assert.That((await RefreshAsync(tokens.RefreshToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase("made up")]
    [TestCase("")]
    public async Task AMadeUpRefreshTokenIsRefused(string token) =>
        Assert.That((int)(await RefreshAsync(token)).StatusCode, Is.AnyOf(400, 401));

    [Test]
    public async Task RestartingTheServerLogsNobodyOut()
    {
        var tokens = await TestServer.GetTokensAsync(_client);
        var cookie = (await TestServer.LogInAsync(_client, useCookie: true)).Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        await _server.StopAsync();

        _server = new TestServer(_server.DataFolder);
        _client = _server.CreateClient(new() { HandleCookies = false });

        Assert.That((await TestServer.GetMeAsync(_client, tokens.AccessToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await RefreshAsync(tokens.RefreshToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _client.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        _client.PostAsJsonAsync("/api/refresh", new { refreshToken });
}
