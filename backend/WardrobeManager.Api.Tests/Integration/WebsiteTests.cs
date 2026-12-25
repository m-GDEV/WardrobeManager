using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace WardrobeManager.Api.Tests.Integration;

public class WebsiteTests
{
    private const string Script = "/_expo/static/js/web/entry-2bc60524531ccd6cef252194bbb051dd.js";

    private readonly TestServer _server = new();
    private WebApplicationFactory<Program> _withWebsite = null!;

    [SetUp]
    public void AddWebsite()
    {
        var folder = Path.Combine(_server.DataFolder, "wwwroot");
        Write("index.html", "<title>the website</title>");
        Write("favicon.png", "icon");
        Write(Script[1..], new string('a', 5000));
        _withWebsite = _server.WithWebHostBuilder(builder => builder.UseWebRoot(folder));

        void Write(string file, string text)
        {
            var path = Path.Combine(folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }

    [TearDown]
    public async Task StopServer()
    {
        await _withWebsite.DisposeAsync();
        await _server.DisposeAsync();
    }

    [TestCase("/")]
    [TestCase("/login")]
    [TestCase("/items/12")]
    public async Task EveryPageOfTheAppGetsTheWebsiteAndChecksForANewerOne(string address)
    {
        var response = await _withWebsite.CreateClient().GetAsync(address);

        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("the website"));
        Assert.That(response.Headers.CacheControl!.NoCache, Is.True);
    }

    [TestCase("GET", "/api/nothing")]
    [TestCase("POST", "/api/register")]
    [TestCase("GET", "/api")]
    [TestCase("GET", "/_expo/static/js/web/gone.js")]
    public async Task AWrongAddressIsNotFoundInsteadOfTheWebsite(string method, string address)
    {
        var response = await _withWebsite.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), address));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain("the website"));
    }

    [Test]
    public async Task OnlyFilesThatNeverChangeAreKeptByTheBrowser()
    {
        var client = _withWebsite.CreateClient();

        Assert.That((await client.GetAsync(Script)).Headers.CacheControl!.MaxAge, Is.EqualTo(TimeSpan.FromDays(365)));
        Assert.That((await client.GetAsync("/favicon.png")).Headers.CacheControl!.NoCache, Is.True);
    }

    [TestCase(Script, true)]
    [TestCase("/api/version", false)]
    public async Task FilesAreCompressedAndTheApiIsNot(string address, bool compressed)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Add("Accept-Encoding", "br");

        var response = await _withWebsite.CreateClient().SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Content.Headers.ContentEncoding, compressed ? Is.EqualTo(["br"]) : Is.Empty);
    }

    [Test]
    public async Task WithoutTheWebsiteOnlyTheApiAnswers()
    {
        var client = _server.CreateClient();

        Assert.That((await client.GetAsync("/")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await client.GetAsync("/api/version")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("172.18.0.1", "https", true)]
    [TestCase("192.168.1.5", "https", true)]
    [TestCase("192.168.1.5", null, false)]
    [TestCase("203.0.113.7", "https", false)]
    public async Task TheCookieIsOnlyForHttpsWhenAProxyOnAPrivateNetworkSaysSo(string from, string? protocol, bool secure)
    {
        await using var server = _server.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IStartupFilter>(new ComesFrom(IPAddress.Parse(from)))));
        var client = server.CreateClient();
        await client.PostAsJsonAsync("/api/setup", TestServer.Account());
        if (protocol is not null) client.DefaultRequestHeaders.Add("X-Forwarded-Proto", protocol);

        var response = await TestServer.LogInAsync(client, useCookie: true);

        Assert.That(response.Headers.GetValues("Set-Cookie").Single().Contains("secure"), Is.EqualTo(secure));
    }

    private sealed class ComesFrom(IPAddress address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, continueAsync) =>
            {
                context.Connection.RemoteIpAddress = address;
                return continueAsync(context);
            });
            next(app);
        };
    }
}
