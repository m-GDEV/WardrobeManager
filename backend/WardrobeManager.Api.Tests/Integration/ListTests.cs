using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Lists;

namespace WardrobeManager.Api.Tests.Integration;

public class ListTests
{
    private TestServer _server = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task StartServer()
    {
        _server = new TestServer();
        _client = await _server.SetUpAndLogInAsync();
    }

    [TearDown]
    public async Task StopServer()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    [Test]
    public async Task ANewAccountStartsWithLists()
    {
        var lists = await GetListsAsync();

        Assert.That(lists.Categories.Where(c => c.IsDefaultForGroup).Select(c => c.Group), Is.EqualTo(Enum.GetValues<ClothingGroup>()));
        Assert.That(lists.Categories.Select(c => c.Name), Does.Contain("T-shirt").And.Contain("Jeans"));
        Assert.That(lists.Colours.Select(c => c.Name), Is.Ordered.And.Contain("Navy"));
        Assert.That(lists.Seasons.Select(s => s.Name), Is.EqualTo(new[] { "Spring", "Summer", "Autumn", "Winter" }));
        Assert.That(lists.Sizes.Select(s => s.Name), Is.EqualTo(new[] { "XS", "S", "M", "L", "XL", "XXL", "One size" }));
    }

    [Test]
    public async Task ListsCanBeChanged()
    {
        await AddAsync("categories", new { group = "top", name = "  Kurta " });
        var colour = await AddAsync("colours", new { name = "Teal", hex = "#008080" });
        await AddAsync("seasons", new { name = "Rainy" });
        await PutAsync($"colours/{colour}", new { name = "teal", hex = "#0A8080" });

        var lists = await GetListsAsync();
        Assert.That(lists.Categories.Single(c => c.Name == "Kurta").Group, Is.EqualTo(ClothingGroup.Top));
        Assert.That(lists.Colours.Single(c => c.Id == colour), Is.EqualTo(new ColourSummary(colour, "teal", "#0a8080", 0)));
        Assert.That(lists.Seasons[^1].Name, Is.EqualTo("Rainy"));

        await PutAsync($"categories/{lists.Categories.First(c => c.IsDefaultForGroup).Id}", new { name = "Any hat" });
        Assert.That((await GetListsAsync()).Categories.Single(c => c is { IsDefaultForGroup: true, Group: ClothingGroup.Hat }).Name, Is.EqualTo("Any hat"));
    }

    [TestCase("categories", "{\"group\":\"top\",\"name\":\"t-SHIRT\"}", "Name")]
    [TestCase("colours", "{\"name\":\"NAVY\",\"hex\":\"#000000\"}", "Name")]
    [TestCase("colours", "{\"name\":\"Teal\",\"hex\":\"teal\"}", "Hex")]
    [TestCase("seasons", "{\"name\":\"winter\"}", "Name")]
    [TestCase("sizes", "{\"name\":\"xl\"}", "Name")]
    [TestCase("sizes", "{\"name\":\" \"}", "Name")]
    public async Task DuplicatesAndBadColoursAreRefused(string list, string body, string field)
    {
        var response = await _client.PostAsync($"/api/{list}", new StringContent(body, null, "application/json"));
        Assert.That(await TestServer.GetProblemFieldAsync(response), Is.EqualTo(field));
    }

    [Test]
    public async Task AnItemKeepsItsDetails()
    {
        var lists = await GetListsAsync();
        var item = await AddItemAsync(lists.Categories[0].Id, [lists.Colours[0].Id, lists.Colours[1].Id, lists.Colours[0].Id], [lists.Seasons[2].Id]);

        var saved = await GetItemAsync(item);
        Assert.That((saved.Name, saved.CategoryId, saved.Size), Is.EqualTo(("Favourite", (Guid?)lists.Categories[0].Id, "M")));
        Assert.That(saved.ColourIds, Is.EquivalentTo(new[] { lists.Colours[0].Id, lists.Colours[1].Id }));
        Assert.That(saved.SeasonIds, Is.EqualTo(new[] { lists.Seasons[2].Id }));
        Assert.That((await GetListsAsync()).Colours[0].ItemCount, Is.EqualTo(1));

        await PutAsync($"items/{item}", new { name = " ", colourIds = new[] { lists.Colours[1].Id }, seasonIds = Array.Empty<Guid>() });
        saved = await GetItemAsync(item);
        Assert.That((saved.Name, saved.CategoryId, saved.Size), Is.EqualTo(((string?)null, (Guid?)null, (string?)null)));
        Assert.That((saved.ColourIds.Single(), saved.SeasonIds.Length), Is.EqualTo((lists.Colours[1].Id, 0)));
    }

    [Test]
    public async Task ItemsFollowTheirSize()
    {
        var item = await AddItemAsync(null, [], []);
        async Task GiveAsync(string size) => await PutAsync($"items/{item}", new { size, colourIds = Array.Empty<Guid>(), seasonIds = Array.Empty<Guid>() });
        async Task<string?> SizeAsync() => (await GetItemAsync(item)).Size;

        await GiveAsync(" xl ");
        Assert.That(await SizeAsync(), Is.EqualTo("XL"), "It's written like in the list.");
        // Older apps have no list, and let people type.
        await GiveAsync("42");
        var lists = await GetListsAsync();
        Assert.That((lists.Sizes[^1].Name, lists.Sizes[^1].ItemCount, lists.Sizes.Length), Is.EqualTo(("42", 1, 8)));

        await PutAsync($"sizes/{lists.Sizes[^1].Id}", new { name = "EU 42" });
        Assert.That(await SizeAsync(), Is.EqualTo("EU 42"));
        await DeleteAsync($"sizes/{lists.Sizes[^1].Id}?replacementId={lists.Sizes[0].Id}");
        Assert.That(await SizeAsync(), Is.EqualTo("XS"));
        await DeleteAsync($"sizes/{lists.Sizes[0].Id}");
        Assert.That(await SizeAsync(), Is.Null);
    }

    [Test]
    public async Task DeletingWithAReplacementMovesTheItems()
    {
        var lists = await GetListsAsync();
        Guid shirt = lists.Categories.Single(c => c.Name == "Shirt").Id, coat = lists.Categories.Single(c => c.Name == "Coat").Id;
        Guid[] colours = [.. lists.Colours.Select(c => c.Id)], seasons = [.. lists.Seasons.Select(s => s.Id)];
        var one = await AddItemAsync(shirt, [colours[0]], [seasons[0]]);
        var both = await AddItemAsync(shirt, [colours[0], colours[1]], [seasons[0], seasons[1]]);

        await DeleteAsync($"categories/{shirt}?replacementId={coat}");
        await DeleteAsync($"colours/{colours[0]}?replacementId={colours[1]}");
        await DeleteAsync($"seasons/{seasons[0]}?replacementId={seasons[1]}");

        foreach (var id in new[] { one, both })
        {
            var item = await GetItemAsync(id);
            Assert.That((item.CategoryId, item.ColourIds.Single(), item.SeasonIds.Single()), Is.EqualTo(((Guid?)coat, colours[1], seasons[1])));
        }
    }

    [Test]
    public async Task DeletingWithoutAReplacementFallsBack()
    {
        var lists = await GetListsAsync();
        var shirt = lists.Categories.Single(c => c.Name == "Shirt").Id;
        var item = await AddItemAsync(shirt, [lists.Colours[0].Id], [lists.Seasons[0].Id]);

        await DeleteAsync($"categories/{shirt}");
        await DeleteAsync($"colours/{lists.Colours[0].Id}");
        await DeleteAsync($"seasons/{lists.Seasons[0].Id}");

        var saved = await GetItemAsync(item);
        Assert.That(saved.CategoryId, Is.EqualTo(lists.Categories.Single(c => c is { Group: ClothingGroup.Top, IsDefaultForGroup: true }).Id));
        Assert.That((saved.ColourIds.Length, saved.SeasonIds.Length), Is.EqualTo((0, 0)));
    }

    [Test]
    public async Task ADefaultTypeAndABadReplacementAreRefused()
    {
        var lists = await GetListsAsync();
        var standard = await _client.DeleteAsync($"/api/categories/{lists.Categories.First(c => c.IsDefaultForGroup).Id}");
        Assert.That(standard.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        foreach (var (list, id) in new[] { ("categories", lists.Categories[0].Id), ("colours", lists.Colours[0].Id), ("seasons", lists.Seasons[0].Id), ("sizes", lists.Sizes[0].Id) })
        foreach (var replacement in new[] { id, Guid.NewGuid() })
            Assert.That(await TestServer.GetProblemFieldAsync(await _client.DeleteAsync($"/api/{list}/{id}?replacementId={replacement}")), Is.EqualTo("ReplacementId"));

        Assert.That(JsonSerializer.Serialize(await GetListsAsync()), Is.EqualTo(JsonSerializer.Serialize(lists)));
    }

    [Test]
    public async Task NothingOfSomeoneElseCanBeSeenOrUsed()
    {
        var mine = await GetListsAsync();
        var item = await AddItemAsync(null, [], []);
        var (category, colour, season, size, theirItem) = await AddSomeoneElseAsync();

        foreach (var address in new[] { $"categories/{category}", $"colours/{colour}", $"seasons/{season}", $"sizes/{size}" })
        {
            Assert.That((await _client.DeleteAsync($"/api/{address}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await _client.PutAsJsonAsync($"/api/{address}", new { name = "Mine", hex = "#000000" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        Assert.That((await _client.PutAsJsonAsync($"/api/items/{theirItem}", Details(null, [], []))).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        foreach (var (details, field) in new[] { (Details(category, [], []), "CategoryId"), (Details(null, [colour], []), "ColourIds"), (Details(null, [], [season]), "SeasonIds") })
            Assert.That(await TestServer.GetProblemFieldAsync(await _client.PutAsJsonAsync($"/api/items/{item}", details)), Is.EqualTo(field));
        Assert.That(await TestServer.GetProblemFieldAsync(await _client.DeleteAsync($"/api/colours/{mine.Colours[0].Id}?replacementId={colour}")), Is.EqualTo("ReplacementId"));

        var lists = await GetListsAsync();
        Assert.That((lists.Categories.Length, lists.Colours.Length, lists.Seasons.Length), Is.EqualTo((mine.Categories.Length, mine.Colours.Length, mine.Seasons.Length)));

        // The same size of someone else keeps its own name and items.
        var mySize = mine.Sizes[0];
        await PutAsync($"sizes/{mySize.Id}", new { name = "Tiny" });
        await DeleteAsync($"sizes/{mySize.Id}");

        // Even if the code above had a mistake, the database refuses it.
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        Assert.That((await db.Sizes.SingleAsync(s => s.Id == size)).Name, Is.EqualTo("XS"));
        Assert.That((await db.Items.SingleAsync(i => i.Id == theirItem)).Size, Is.EqualTo("XS"));
        var me = await db.Users.Where(u => u.Email == TestServer.Email).Select(u => u.Id).SingleAsync();
        db.ItemColours.Add(new ItemColour { ItemId = item, ColourId = colour, UserId = me });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private async Task<(Guid Category, Guid Colour, Guid Season, Guid Size, Guid Item)> AddSomeoneElseAsync()
    {
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var other = new User { Name = "Other", UserName = "other@example.com", Email = "other@example.com" };
        db.Users.Add(other);
        await db.SaveChangesAsync();
        StartingLists.Add(db, other.Id, DateTimeOffset.UtcNow);
        var item = new Item { Id = Guid.NewGuid(), UserId = other.Id, Size = "XS" };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return (db.Categories.Local.First().Id, db.Colours.Local.First().Id, db.Seasons.Local.First().Id, db.Sizes.Local.First().Id, item.Id);
    }

    private static object Details(Guid? categoryId, Guid[] colourIds, Guid[] seasonIds) => new { name = " Favourite ", categoryId, size = "M", notes = "Soft", colourIds, seasonIds };

    private async Task<Guid> AddItemAsync(Guid? categoryId, Guid[] colourIds, Guid[] seasonIds)
    {
        var item = (await TestServer.UploadAsync(_client)).ItemId;
        await PutAsync($"items/{item}", Details(categoryId, colourIds, seasonIds));
        return item;
    }

    private async Task<AllLists> GetListsAsync() => (await _client.GetFromJsonAsync<AllLists>("/api/lists", TestServer.Json))!;

    private async Task<ItemSummary> GetItemAsync(Guid id) => (await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Single(i => i.Id == id);

    private async Task<Guid> AddAsync(string list, object body)
    {
        var response = await _client.PostAsJsonAsync($"/api/{list}", body);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Created>())!.Id;
    }

    private async Task PutAsync(string address, object body)
    {
        var response = await _client.PutAsJsonAsync($"/api/{address}", body);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), await response.Content.ReadAsStringAsync());
    }

    private async Task DeleteAsync(string address)
    {
        var response = await _client.DeleteAsync($"/api/{address}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), await response.Content.ReadAsStringAsync());
    }
}
