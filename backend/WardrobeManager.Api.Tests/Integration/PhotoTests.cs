using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Photos;

namespace WardrobeManager.Api.Tests.Integration;

public class PhotoTests
{
    private const string Jpeg = "sideways-with-location.jpg";
    private const string Heic = "sideways-with-location.heic";
    private const string Png = "transparent.png";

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

    [TestCase(Jpeg, "image/jpeg", 300, 600)]
    [TestCase(Heic, "image/heic", 300, 600)]
    [TestCase(Png, "image/png", 500, 200)]
    public async Task APhotoIsKeptExactlyAndShown(string file, string type, int width, int height)
    {
        var photo = await UploadAsync(Fixture(file));

        var original = await _client.GetAsync($"/api/photos/{photo.PhotoId}/original");
        Assert.That(await original.Content.ReadAsByteArrayAsync(), Is.EqualTo(Fixture(file)));
        Assert.That(original.Content.Headers.ContentType!.MediaType, Is.EqualTo(type));
        Assert.That(original.Headers.CacheControl!.Private, Is.True);

        var item = (await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Single();
        Assert.That((item.Id, item.PhotoId, item.Width, item.Height), Is.EqualTo((photo.ItemId, photo.PhotoId, width, height)));
        Assert.That(item.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [TestCase(Jpeg)]
    [TestCase(Heic)]
    public async Task SmallVersionsAreUprightAndSayNothingAboutThePlace(string file)
    {
        // Otherwise the test would pass without any location to remove.
        using (var original = new MagickImage(Fixture(file)))
            Assert.That(original.GetExifProfile()?.GetValue(ExifTag.GPSLatitude), Is.Not.Null);

        var photo = await UploadAsync(Fixture(file));

        using var small = await GetImageAsync(photo, "small");
        using var large = await GetImageAsync(photo, "large");
        Assert.That((small.Width, small.Height), Is.EqualTo((200, 400)));
        Assert.That((large.Width, large.Height), Is.EqualTo((300, 600)), "A version is never larger than the original.");
        foreach (var version in new[] { small, large })
        {
            Assert.That(version.ProfileNames, Is.Empty);
            Assert.That(ColourAt(version, 0.5, 0.2), Is.EqualTo("red"));
            Assert.That(ColourAt(version, 0.5, 0.8), Is.EqualTo("blue"));
        }
    }

    [Test]
    public async Task ABigPhotoGetsSmallerVersions()
    {
        using var big = new MagickImage(MagickColors.Red, 4000, 3000);
        var photo = await UploadAsync(big.ToByteArray(MagickFormat.Jpeg));

        using var small = await GetImageAsync(photo, "small");
        using var large = await GetImageAsync(photo, "large");
        Assert.That((small.Width, small.Height), Is.EqualTo((400, 300)));
        Assert.That((large.Width, large.Height), Is.EqualTo((1600, 1200)));
    }

    [Test]
    public async Task TransparentPartsStayTransparent()
    {
        using var small = await GetImageAsync(await UploadAsync(Fixture(Png)), "small");

        Assert.That(small.GetPixels().GetPixel(350, 80).ToColor()!.A, Is.Zero);
    }

    [Test]
    public async Task ColoursOfAnotherColourSpaceAreConverted()
    {
        using var wide = new MagickImage(new MagickColor("#00c800"), 50, 50);
        wide.SetProfile(ColorProfiles.AdobeRGB1998);
        using var expected = wide.Clone();
        expected.TransformColorSpace(ColorProfiles.SRGB);
        var expectedColour = expected.GetPixels().GetPixel(25, 25).ToColor()!;
        Assert.That(expectedColour.G, Is.Not.EqualTo(200), "The conversion has to change the colour for this test to mean anything.");

        using var small = await GetImageAsync(await UploadAsync(wide.ToByteArray(MagickFormat.Png)), "small");

        Assert.That(small.GetPixels().GetPixel(25, 25).ToColor()!.G, Is.EqualTo(expectedColour.G).Within(4));
    }

    private static IEnumerable<TestCaseData> NotPhotos()
    {
        yield return new TestCaseData(Array.Empty<byte>()).SetArgDisplayNames("nothing");
        yield return new TestCaseData(Encoding.UTF8.GetBytes("just text")).SetArgDisplayNames("text");
        yield return new TestCaseData(Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg" width="9" height="9"/>""")).SetArgDisplayNames("svg");
        yield return new TestCaseData(Fixture(Jpeg)[..200]).SetArgDisplayNames("start of a jpeg");
        yield return new TestCaseData(Fixture(Heic)[..200]).SetArgDisplayNames("start of a heic");
        yield return new TestCaseData(Fixture(Png)[..40]).SetArgDisplayNames("start of a png");
        using var gif = new MagickImage(MagickColors.Red, 9, 9);
        yield return new TestCaseData(gif.ToByteArray(MagickFormat.Gif)).SetArgDisplayNames("gif");
    }

    [TestCaseSource(nameof(NotPhotos))]
    public async Task AnythingElseIsRefusedAndLeavesNothingBehind(byte[] bytes)
    {
        var response = await SendAsync(_client, Guid.NewGuid(), bytes);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("photo"));
        await AssertStoredAsync(0);
    }

    [Test]
    public async Task APhotoWithTooManyPixelsIsRefusedBeforeOpeningIt()
    {
        // Says 20,000 by 20,000 pixels, without having them.
        var bytes = Fixture(Jpeg);
        var size = bytes.AsSpan().IndexOf(new byte[] { 0xFF, 0xC0, 0x00, 0x11, 0x08 }) + 5;
        new byte[] { 0x4E, 0x20, 0x4E, 0x20 }.CopyTo(bytes, size);

        var response = await SendAsync(_client, Guid.NewGuid(), bytes);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("100 megapixels"));
        await AssertStoredAsync(0);
    }

    [Test]
    public async Task ATooLargeFileIsRefusedAndLeavesNothingBehind()
    {
        var response = await SendAsync(_client, Guid.NewGuid(), new byte[UploadPhoto.MaxBytes + 1]);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
        await AssertStoredAsync(0);
    }

    [Test]
    public async Task AnUploadThatIsCutOffLeavesNothingBehind()
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/uploads/{Guid.NewGuid()}") { Content = new StreamContent(new BrokenStream(Fixture(Jpeg))) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        Assert.That(async () => await _client.SendAsync(request), Throws.Exception);
        Assert.That(() => Directory.GetFileSystemEntries(Path.Combine(_server.DataFolder, "photos", "unfinished")), Is.Empty.After(5000, 50));
        await AssertStoredAsync(0);
    }

    [Test]
    public async Task SendingTheSameUploadAgainAddsNothing()
    {
        var uploadId = Guid.NewGuid();
        var first = await UploadAsync(Fixture(Jpeg), uploadId);

        Assert.That(await UploadAsync(Fixture(Jpeg), uploadId), Is.EqualTo(first));

        var atOnce = Guid.NewGuid();
        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => UploadAsync(Fixture(Jpeg), atOnce)));
        Assert.That(answers.Distinct().Count(), Is.EqualTo(1));
        await AssertStoredAsync(2);
    }

    [Test]
    public async Task PhotosNeedALogin()
    {
        var photo = await UploadAsync(Fixture(Jpeg));
        var stranger = _server.CreateClient();

        foreach (var size in new[] { "small", "large", "original" })
            Assert.That((await stranger.GetAsync($"/api/photos/{photo.PhotoId}/{size}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await stranger.GetAsync("/api/items")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await SendAsync(stranger, Guid.NewGuid(), Fixture(Jpeg))).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task PhotosOfSomeoneElseDoNotExist()
    {
        var uploadId = Guid.NewGuid();
        var photo = await UploadAsync(Fixture(Jpeg), uploadId);
        await GiveEverythingToSomeoneElseAsync();

        foreach (var size in new[] { "small", "large", "original" })
            Assert.That((await _client.GetAsync($"/api/photos/{photo.PhotoId}/{size}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json), Is.Empty);

        // The same upload id is free for everyone, and doesn't give away that someone else used it.
        var mine = await UploadAsync(Fixture(Jpeg), uploadId);
        Assert.That(mine.PhotoId, Is.Not.EqualTo(photo.PhotoId));
    }

    [Test]
    public async Task OtherSizesDoNotExist()
    {
        var photo = await UploadAsync(Fixture(Jpeg));

        Assert.That((await _client.GetAsync($"/api/photos/{photo.PhotoId}/huge")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task NewItemsComeFirst()
    {
        var older = await UploadAsync(Fixture(Jpeg));
        _server.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await UploadAsync(Fixture(Png));

        var items = await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json);

        Assert.That(items!.Select(i => i.Id), Is.EqualTo(new[] { newer.ItemId, older.ItemId }));
    }

    private static byte[] Fixture(string file) => File.ReadAllBytes(TestFiles.PathTo($"Photos/{file}"));

    // The content type is wrong on purpose. Only the content counts.
    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid uploadId, byte[] bytes, bool allowDuplicate = true)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/gif");
        return client.PutAsync($"/api/uploads/{uploadId}?allowDuplicate={allowDuplicate}", content);
    }

    private async Task<UploadedPhoto> UploadAsync(byte[] bytes, Guid? uploadId = null)
    {
        var response = await SendAsync(_client, uploadId ?? Guid.NewGuid(), bytes);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<UploadedPhoto>())!;
    }

    [Test]
    public async Task ThePhotoFromTheClosetIsSkippedUnlessAskedFor()
    {
        var photo = await UploadAsync(Fixture(Png));
        await UploadAsync(Fixture(Jpeg));
        var again = Guid.NewGuid();
        Assert.That((await SendAsync(_client, again, Fixture(Png), allowDuplicate: false)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        await AssertStoredAsync(2);
        Assert.That((await SendAsync(_client, again, Fixture(Png))).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await AssertStoredAsync(3);

        // Once every copy is in Recently deleted, it isn't in the closet any more.
        foreach (var item in (await _client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!) await _client.DeleteAsync($"/api/items/{item.Id}");
        Assert.That((await SendAsync(_client, Guid.NewGuid(), Fixture(Png), allowDuplicate: false)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private async Task<MagickImage> GetImageAsync(UploadedPhoto photo, string size) =>
        new(await _client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/{size}"));

    private static string ColourAt(MagickImage image, double x, double y)
    {
        var colour = image.GetPixels().GetPixel((int)(image.Width * x), (int)(image.Height * y)).ToColor()!;
        return colour.R > 200 && colour.B < 60 ? "red" : colour.B > 200 && colour.R < 60 ? "blue" : colour.ToString();
    }

    private async Task GiveEverythingToSomeoneElseAsync()
    {
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var other = new User { Name = "Other", UserName = "other@example.com", Email = "other@example.com" };
        db.Users.Add(other);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"PRAGMA foreign_keys = OFF; UPDATE Item SET UserId = {other.Id}; UPDATE ItemPhoto SET UserId = {other.Id}; PRAGMA foreign_keys = ON;");
    }

    private async Task AssertStoredAsync(int count)
    {
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        Assert.That((await db.Items.CountAsync(), await db.ItemPhotos.CountAsync()), Is.EqualTo((count, count)));

        var photos = Path.Combine(_server.DataFolder, "photos");
        Assert.That(Directory.GetDirectories(photos).Select(Path.GetFileName).Count(name => name != "unfinished"), Is.EqualTo(count));
        Assert.That(Directory.GetFileSystemEntries(Path.Combine(photos, "unfinished")), Is.Empty);
    }

    /// <summary>Sends half and then fails, like a phone that loses its connection.</summary>
    private sealed class BrokenStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken stop = default) =>
            Position >= Length / 2 ? throw new IOException("Connection lost") : base.ReadAsync(buffer[..Math.Min(buffer.Length, 100)], stop);
    }
}
