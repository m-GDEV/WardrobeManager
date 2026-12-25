using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Tests.Rules;

/// <summary>
/// The server's half of the proof that both sides check the same way. The app's half is generatedRules.test.ts,
/// which reads the same cases.json and the example-api.json written here.
/// </summary>
public class RuleTests
{
    private static readonly JsonObject Cases = JsonNode.Parse(File.ReadAllText(TestFiles.PathTo("Rules/cases.json")))!.AsObject();

    private static IEnumerable<TestCaseData> Changes() => Cases["changes"]!.AsArray().Select(change =>
        new TestCaseData(change!["field"]!.GetValue<string>(), change["value"]?.ToJsonString() ?? "null", change["ok"]!.GetValue<bool>()));

    [TestCaseSource(nameof(Changes))]
    public async Task TheServerAgreesWithTheCase(string field, string value, bool ok)
    {
        await using var server = await StartAsync(app => app.MapPost("/example", (ExampleRequest _) => Results.Ok()));
        var request = Cases["valid"]!.DeepClone();
        request[field] = JsonNode.Parse(value);

        var response = await server.GetTestClient().PostAsJsonAsync("/example", request);

        Assert.That(response.StatusCode, Is.EqualTo(ok ? HttpStatusCode.OK : HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task TheExampleFileMatchesTheServer()
    {
        await using var server = await StartAsync(app => app.MapPost("/example", (ExampleRequest _) => Results.Ok()));

        await TestFiles.CompareAsync("Rules/example-api.json", await server.GetTestClient().GetStringAsync("/openapi/v1.json"));
    }

    public record Unsupported([CreditCard] string Card);
    public record TwoPatterns([EmailAddress, RegularExpression("a+")] string Text);

    [Test]
    public async Task ARuleTheAppCannotCheckIsRefused()
    {
        await using var unsupported = await StartAsync(app => app.MapPost("/example", (Unsupported _) => Results.Ok()));
        await using var twoPatterns = await StartAsync(app => app.MapPost("/example", (TwoPatterns _) => Results.Ok()));

        Assert.That(async () => await unsupported.GetTestClient().GetStringAsync("/openapi/v1.json"), Throws.InstanceOf<NotSupportedException>());
        Assert.That(async () => await twoPatterns.GetTestClient().GetStringAsync("/openapi/v1.json"), Throws.InstanceOf<NotSupportedException>());
    }

    private static async Task<WebApplication> StartAsync(Action<IEndpointRouteBuilder> map)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.AddApiDescription();
        builder.Services.AddValidation();
        var app = builder.Build();
        app.MapOpenApi();
        map(app);
        await app.StartAsync();
        return app;
    }
}
