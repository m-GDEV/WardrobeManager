using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WardrobeManager.Api.Features.Account;

namespace WardrobeManager.Api.Tests.Integration;

public class AccountTests
{
    private const string NewPassword = "a brand new password";

    private TestServer _server = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task StartServer()
    {
        _server = new TestServer();
        _client = await _server.SetUpAsync();
        await TestServer.LogInAsync(_client, useCookie: true);
    }

    [TearDown]
    public async Task StopServer()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    [Test]
    public async Task TheNameCanBeChanged()
    {
        var response = await _client.PutAsJsonAsync("/api/me/name", new { name = "  Robin " });

        Assert.That(await response.Content.ReadFromJsonAsync<Me>(), Is.EqualTo(new Me("Robin", TestServer.Email, false, true, false)));
        Assert.That(await (await TestServer.GetMeAsync(_client)).Content.ReadFromJsonAsync<Me>(), Is.EqualTo(new Me("Robin", TestServer.Email, false, true, false)));
    }

    [Test]
    public async Task TheTutorialIsRememberedWithTheAccount()
    {
        Assert.That((await _server.CreateClient().PostAsync("/api/me/tutorial", null)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await _client.PostAsync("/api/me/tutorial", null)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That((await (await TestServer.GetMeAsync(_client)).Content.ReadFromJsonAsync<Me>())!.HasSeenTutorial, Is.True);
    }

    [TestCase("/api/me/name", """{"name":"Robin"}""")]
    [TestCase("/api/me/password", """{"currentPassword":"correct horse battery","newPassword":"a brand new password"}""")]
    public async Task ChangesNeedALogin(string address, string body)
    {
        var response = await _server.CreateClient().PutAsync(address, new StringContent(body, new MediaTypeHeaderValue("application/json")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ANewPasswordLogsOutOtherDevicesAtOnce()
    {
        var phone = await TestServer.GetTokensAsync(_server.CreateClient());
        var otherBrowser = _server.CreateClient();
        await TestServer.LogInAsync(otherBrowser, useCookie: true);

        var response = await ChangePasswordAsync(TestServer.Password);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.OK), "this browser");
        Assert.That((await TestServer.GetMeAsync(otherBrowser)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "other browser");
        Assert.That((await TestServer.GetMeAsync(_server.CreateClient(), phone.AccessToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "phone");
        Assert.That((await _client.PostAsJsonAsync("/api/refresh", new { phone.RefreshToken })).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await TestServer.LogInAsync(otherBrowser, true)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "old password");
        Assert.That((await TestServer.LogInAsync(otherBrowser, true, NewPassword)).StatusCode, Is.EqualTo(HttpStatusCode.OK), "new password");
    }

    [Test]
    public async Task ThePhoneThatChangesThePasswordGetsNewTokens()
    {
        var phone = _server.CreateClient();
        phone.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await TestServer.GetTokensAsync(phone)).AccessToken);

        var response = await ChangePasswordAsync(TestServer.Password, phone);
        var tokens = (await response.Content.ReadFromJsonAsync<Tokens>())!;

        Assert.That(response.Headers.Contains("Set-Cookie"), Is.False);
        Assert.That((await TestServer.GetMeAsync(_server.CreateClient(), tokens.AccessToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _client.PostAsJsonAsync("/api/refresh", new { tokens.RefreshToken })).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task TheCurrentPasswordHasToBeRightAndCantBeGuessed()
    {
        var response = await ChangePasswordAsync("wrong password");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("CurrentPassword").And.Contain("This isn't your current password."));

        for (var i = 0; i < 4; i++) await ChangePasswordAsync("wrong password");

        Assert.That((await ChangePasswordAsync(TestServer.Password)).StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task TheResetCommandGivesANewPasswordAndLogsEveryoneOut()
    {
        var other = _server.CreateClient();
        for (var i = 0; i < 5; i++) await TestServer.LogInAsync(other, useCookie: true, "wrong password");
        var output = new StringWriter();

        Assert.That(await ResetPassword.RunAsync(_server.Services, output), Is.Zero);

        Assert.That(output.ToString(), Does.Contain(TestServer.Email));
        var password = output.ToString().Split("New password: ")[1].Split('\n')[0].Trim();
        Assert.That((await TestServer.GetMeAsync(_client)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await TestServer.LogInAsync(other, true)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "old password");
        Assert.That((await TestServer.LogInAsync(other, true, password)).StatusCode, Is.EqualTo(HttpStatusCode.OK), "new password, although login was blocked");
    }

    [Test]
    public async Task TheResetCommandNeedsAnAccount()
    {
        await using var server = new TestServer();
        var output = new StringWriter();

        Assert.That(await ResetPassword.RunAsync(server.Services, output), Is.EqualTo(1));
        Assert.That(output.ToString(), Does.Contain("no account yet"));
    }

    private Task<HttpResponseMessage> ChangePasswordAsync(string current, HttpClient? client = null) =>
        (client ?? _client).PutAsJsonAsync("/api/me/password", new { currentPassword = current, newPassword = NewPassword });
}
