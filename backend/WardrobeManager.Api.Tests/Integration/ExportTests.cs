using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WardrobeManager.Api.Features.Lists;

namespace WardrobeManager.Api.Tests.Integration;

public class ExportTests
{
    [Test]
    public async Task TheFileHasAllDataAndTheOriginalPhotos()
    {
        await using var server = new TestServer();
        var client = await server.SetUpAndLogInAsync();
        var coat = await TestServer.UploadAsync(client);
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        var heic = await TestServer.UploadAsync(client, file: "sideways-with-location.heic");
        await client.DeleteAsync($"/api/items/{heic.ItemId}");
        var lists = (await client.GetFromJsonAsync<AllLists>("/api/lists", TestServer.Json))!;
        await client.PutAsJsonAsync($"/api/items/{coat.ItemId}", new
        {
            name = "Été / \"../coat\" 🧥", size = "M", notes = "Warm",
            categoryId = lists.Categories.Single(c => c.Name == "Coat").Id,
            colourIds = new[] { lists.Colours.Single(c => c.Name == "Navy").Id },
            seasonIds = new[] { lists.Seasons[3].Id, lists.Seasons[2].Id },
        });

        await client.PostAsJsonAsync("/api/outfits", new { name = "Cold day", itemIds = new[] { coat.ItemId } });
        await client.PostAsJsonAsync("/api/plans", new { date = "2026-12-24", itemIds = new[] { coat.ItemId } });

        var response = await client.GetAsync("/api/export");
        Assert.That(response.Content.Headers.ContentDisposition!.FileName, Does.Match(@"^""?wardrobe-\d{4}-\d\d-\d\d\.zip""?$"));
        await using var zip = new ZipArchive(await response.Content.ReadAsStreamAsync());
        Assert.That(zip.Entries.Select(e => e.FullName), Is.EqualTo(new[] { "wardrobe.json", "photos/0001-ete-coat-1.png", "photos/0002-item-1.heic" }));
        Assert.That(await ReadAsync(zip.Entries[1]), Is.EqualTo(await File.ReadAllBytesAsync(TestFiles.PathTo("Photos/transparent.png"))));
        Assert.That(await ReadAsync(zip.Entries[2]), Is.EqualTo(await File.ReadAllBytesAsync(TestFiles.PathTo("Photos/sideways-with-location.heic"))));

        var data = JsonNode.Parse(await ReadAsync(zip.Entries[0]))!;
        var item = data["items"]![0]!;
        Assert.That(item["name"]!.GetValue<string>(), Is.EqualTo("Été / \"../coat\" 🧥"));
        Assert.That((item["type"]!.GetValue<string>(), item["size"]!.GetValue<string>(), item["notes"]!.GetValue<string>()), Is.EqualTo(("Coat", "M", "Warm")));
        Assert.That(item["colours"]!.ToJsonString(), Is.EqualTo("[\"Navy\"]"));
        Assert.That(item["seasons"]!.ToJsonString(), Is.EqualTo("[\"Autumn\",\"Winter\"]"));
        Assert.That(item["photos"]![0]!.GetValue<string>(), Is.EqualTo("photos/0001-ete-coat-1.png"));
        Assert.That((data["outfits"]![0]!["name"]!.GetValue<string>(), data["outfits"]![0]!["itemNumbers"]!.ToJsonString()), Is.EqualTo(("Cold day", "[1]")));
        Assert.That((data["days"]![0]!["date"]!.GetValue<string>(), data["days"]![0]!["itemNumbers"]!.ToJsonString()), Is.EqualTo(("2026-12-24", "[1]")));
        Assert.That(data["items"]![1]!["deletedAt"], Is.Not.Null);
        Assert.That((data["types"]!.AsArray().Count, data["colours"]!.AsArray().Count, data["seasons"]!.AsArray().Count, data["sizes"]!.AsArray().Count),
            Is.EqualTo((lists.Categories.Length, lists.Colours.Length, lists.Seasons.Length, lists.Sizes.Length)));
    }

    [Test]
    public async Task ItNeedsALoginAndHasNoPassword()
    {
        await using var server = new TestServer();
        var client = await server.SetUpAndLogInAsync();
        Assert.That((await server.CreateClient().GetAsync("/api/export")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        await using var zip = new ZipArchive(await (await client.GetAsync("/api/export")).Content.ReadAsStreamAsync());
        Assert.That(System.Text.Encoding.UTF8.GetString(await ReadAsync(zip.Entries.Single())), Does.Not.Contain("assword"));
    }

    private static async Task<byte[]> ReadAsync(ZipArchiveEntry entry)
    {
        await using var stream = await entry.OpenAsync();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }
}
