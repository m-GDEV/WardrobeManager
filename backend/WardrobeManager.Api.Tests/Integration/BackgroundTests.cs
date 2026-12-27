using System.Net;
using System.Net.Http.Json;
using ImageMagick;
using ImageMagick.Drawing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Account;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Lists;
using WardrobeManager.Api.Features.Photos;

namespace WardrobeManager.Api.Tests.Integration;

public class BackgroundTests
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
    public async Task TheBackgroundGoesAndTheOriginalStays()
    {
        var file = DrawShirt();
        var photo = await UploadAsync(file, "?removeBackground=true");
        Assert.That(await WaitAsync(photo), Is.EqualTo(BackgroundRemovalStatus.Done));

        using var cutOut = new MagickImage(await _client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/large-cutout"));
        // Cut to the shirt, which is 360 of the 600 pixels wide.
        Assert.That(cutOut.Width, Is.InRange(330, 420));
        Assert.That(AlphaAt(cutOut, 0.5, 0.6), Is.EqualTo(255), "The shirt is there.");
        Assert.That(AlphaAt(cutOut, 0.03, 0.97), Is.EqualTo(0), "The space next to it is empty.");
        Assert.That(await _client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/small-cutout"), Is.Not.Empty);
        Assert.That(await _client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/original"), Is.EqualTo(file));

        await ChangeAsync(photo, isRemoved: false);
        Assert.That(await GetStatusAsync(photo), Is.EqualTo(BackgroundRemovalStatus.NotRequested));
        Assert.That((await _client.GetAsync($"/api/photos/{photo.PhotoId}/large-cutout")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await ChangeAsync(photo, isRemoved: true);
        Assert.That(await WaitAsync(photo), Is.EqualTo(BackgroundRemovalStatus.Done));
    }

    [Test]
    public async Task ItIsOnlyDoneWhenAskedFor()
    {
        var photo = await UploadAsync(DrawShirt());
        Assert.That(await GetStatusAsync(photo), Is.EqualTo(BackgroundRemovalStatus.NotRequested));
        Assert.That((await _client.GetFromJsonAsync<Me>("/api/me"))!.RemoveBackgroundsByDefault, Is.False);

        var response = await _client.PutAsJsonAsync("/api/me/backgrounds", new { removeByDefault = true });
        Assert.That((await response.Content.ReadFromJsonAsync<Me>())!.RemoveBackgroundsByDefault, Is.True);
        Assert.That((await _client.GetFromJsonAsync<Me>("/api/me"))!.RemoveBackgroundsByDefault, Is.True);
    }

    [Test]
    public async Task APhotoWithoutClothesFailsAndTheNextOneStillWorks()
    {
        using var empty = new MagickImage(MagickColors.Gray, 300, 300) { Format = MagickFormat.Png };
        var nothing = await UploadAsync(empty.ToByteArray(), "?removeBackground=true");
        var broken = await UploadAsync(DrawShirt("orange"));
        File.Delete(Path.Combine(_server.DataFolder, "photos", broken.PhotoId.ToString(), "large.webp"));
        await ChangeAsync(broken, isRemoved: true);
        var shirt = await UploadAsync(DrawShirt(), "?removeBackground=true");

        Assert.That(await WaitAsync(shirt), Is.EqualTo(BackgroundRemovalStatus.Done));
        Assert.That(await WaitAsync(nothing), Is.EqualTo(BackgroundRemovalStatus.Failed));
        Assert.That(await WaitAsync(broken), Is.EqualTo(BackgroundRemovalStatus.Failed));
    }

    [Test]
    public async Task WaitingPhotosContinueAfterARestart()
    {
        var photo = await UploadAsync(DrawShirt());
        await _server.StopAsync();
        await using (var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={_server.DataFolder}/wardrobe.db;Pooling=False").Options))
            await db.ItemPhotos.ExecuteUpdateAsync(p => p.SetProperty(x => x.Background, BackgroundRemovalStatus.Pending));

        _server = new TestServer(_server.DataFolder);
        _client = _server.CreateClient();
        await TestServer.LogInAsync(_client, useCookie: true);
        Assert.That(await WaitAsync(photo), Is.EqualTo(BackgroundRemovalStatus.Done));
    }

    [TestCase("#1f2a44", "Navy")]
    [TestCase("#b3262e", "Red")]
    [TestCase("#2f6b3a", "Green")]
    public async Task ColoursComeFromTheClothesAndNotTheFloor(string shirt, string colour)
    {
        var photo = await UploadAsync(DrawShirt(shirt));

        var suggested = (await _client.GetFromJsonAsync<SuggestedColours>($"/api/photos/{photo.PhotoId}/colours"))!.ColourIds;

        var colours = (await _client.GetFromJsonAsync<AllLists>("/api/lists", TestServer.Json))!.Colours;
        Assert.That(suggested.Select(id => colours.Single(c => c.Id == id).Name), Is.EqualTo(new[] { colour }));
        Assert.That((await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Single().ColourIds, Is.Empty, "A suggestion isn't saved.");
    }

    [Test]
    public async Task WithoutClothesOrColoursThereIsNoSuggestion()
    {
        using var empty = new MagickImage(MagickColors.Gray, 300, 300) { Format = MagickFormat.Png };
        var nothing = await UploadAsync(empty.ToByteArray());
        Assert.That((await _client.GetFromJsonAsync<SuggestedColours>($"/api/photos/{nothing.PhotoId}/colours"))!.ColourIds, Is.Empty);

        var shirt = await UploadAsync(DrawShirt());
        foreach (var colour in (await _client.GetFromJsonAsync<AllLists>("/api/lists", TestServer.Json))!.Colours) await _client.DeleteAsync($"/api/colours/{colour.Id}");
        Assert.That((await _client.GetFromJsonAsync<SuggestedColours>($"/api/photos/{shirt.PhotoId}/colours"))!.ColourIds, Is.Empty);
    }

    [Test]
    public async Task SomeoneElsesPhotoDoesNotExist()
    {
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var other = new User { Name = "Other", UserName = "other@example.com", Email = "other@example.com" };
        db.Users.Add(other);
        await db.SaveChangesAsync();
        var photo = await UploadAsync(DrawShirt());
        await db.Database.ExecuteSqlAsync($"PRAGMA foreign_keys = OFF; UPDATE Item SET UserId = {other.Id}; UPDATE ItemPhoto SET UserId = {other.Id}; PRAGMA foreign_keys = ON;");

        Assert.That((await _client.PutAsJsonAsync($"/api/photos/{photo.PhotoId}/background", new { isRemoved = true })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _client.GetAsync($"/api/photos/{photo.PhotoId}/colours")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    /// <summary>A dark T-shirt in the middle of a light floor.</summary>
    private static byte[] DrawShirt(string colour = "navy")
    {
        using var image = new MagickImage(new MagickColor("#e8e2d6"), 600, 800);
        new Drawables().FillColor(new MagickColor(colour)).Polygon(
            new PointD(230, 200), new PointD(370, 200), new PointD(480, 290), new PointD(430, 370), new PointD(400, 340),
            new PointD(400, 600), new PointD(200, 600), new PointD(200, 340), new PointD(170, 370), new PointD(120, 290)).Draw(image);
        return image.ToByteArray(MagickFormat.Png);
    }

    private static int AlphaAt(MagickImage image, double x, double y) =>
        image.GetPixels().GetPixel((int)(image.Width * x), (int)(image.Height * y)).ToColor()!.A;

    private async Task<UploadedPhoto> UploadAsync(byte[] file, string more = "")
    {
        var response = await _client.PutAsync($"/api/uploads/{Guid.NewGuid()}{more}", new ByteArrayContent(file) { Headers = { { "Content-Type", "image/png" } } });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<UploadedPhoto>())!;
    }

    private async Task ChangeAsync(UploadedPhoto photo, bool isRemoved) =>
        Assert.That((await _client.PutAsJsonAsync($"/api/photos/{photo.PhotoId}/background", new { isRemoved })).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

    private async Task<BackgroundRemovalStatus> GetStatusAsync(UploadedPhoto photo) =>
        (await _client.GetFromJsonAsync<ItemDetails>($"/api/items/{photo.ItemId}", TestServer.Json))!.Photos.Single().Background;

    private async Task<BackgroundRemovalStatus> WaitAsync(UploadedPhoto photo)
    {
        for (var i = 0; i < 300; i++)
        {
            if (await GetStatusAsync(photo) is var status and not BackgroundRemovalStatus.Pending) return status;
            await Task.Delay(100);
        }
        return BackgroundRemovalStatus.Pending;
    }
}
