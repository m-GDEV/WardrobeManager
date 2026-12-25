using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Tests.Integration;

/// <summary>Sends bad data to every endpoint that takes JSON. PhotoTests does the same for photos. New endpoints are picked up from backend/api.json.</summary>
public class BadDataTests
{
    private static readonly JsonObject Api = JsonNode.Parse(File.ReadAllText(TestFiles.PathTo("../api.json")))!.AsObject();

    private static IEnumerable<TestCaseData> Endpoints() =>
        from path in Api["paths"]!.AsObject()
        from method in path.Value!.AsObject()
        where method.Value!["requestBody"]?["content"]?["application/json"] is not null
        select new TestCaseData(method.Key.ToUpperInvariant(), path.Key);

    [TestCaseSource(nameof(Endpoints))]
    public async Task BadDataIsRefused(string method, string address)
    {
        await using var server = new TestServer();
        // Most endpoints need a login. Setup only works without an account.
        var client = address == "/api/setup" ? server.CreateClient() : await server.SetUpAsync();
        if (address != "/api/setup") await TestServer.LogInAsync(client, useCookie: true);
        var before = await GetUsersAsync(server);
        var schema = Api["paths"]![address]![method.ToLowerInvariant()]!["requestBody"]!["content"]!["application/json"]!["schema"]!["$ref"]!.GetValue<string>();
        var fields = Api["components"]!["schemas"]![schema.Split('/')[^1]]!["properties"]!.AsObject().Select(p => p.Key).ToArray();

        string[] bodies =
        [
            "", "null", "[]", "{", "\"text\"", "{}",
            Fill(fields, _ => null),
            Fill(fields, _ => ""),
            Fill(fields, _ => "   "),
            Fill(fields, _ => new JsonArray(1, 2)),
            Fill(fields, _ => new string('a', 100_000)),
        ];

        foreach (var body in bodies)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), Regex.Replace(address, "{.+?}", Guid.Empty.ToString()))
            {
                Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
            };
            var response = await client.SendAsync(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"{body[..Math.Min(body.Length, 80)]}");
        }

        Assert.That(await GetUsersAsync(server), Is.EqualTo(before));
    }

    private static async Task<string> GetUsersAsync(TestServer server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        return JsonSerializer.Serialize(await scope.ServiceProvider.GetRequiredService<AppDb>().Users.AsNoTracking().ToArrayAsync());
    }

    private static string Fill(string[] fields, Func<string, JsonNode?> value) =>
        new JsonObject(fields.Select(field => KeyValuePair.Create(field, value(field)))).ToJsonString();
}
