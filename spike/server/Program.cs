using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using ImageMagick;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

// Throwaway server for the Expo test. The real backend starts from scratch.
var builder = WebApplication.CreateBuilder(args);
var settings = builder.Configuration.GetSection("Test");
var data = Path.GetFullPath(settings["DataFolder"]!, builder.Environment.ContentRootPath);
var web = Path.GetFullPath(settings["WebFolder"]!, builder.Environment.ContentRootPath);
var password = settings["Password"]!;
Directory.CreateDirectory(Path.Combine(data, "original"));
Directory.CreateDirectory(Path.Combine(data, "small"));

// The keys sit next to the photos, so a restart doesn't log everyone out.
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(data, "keys")));
builder.Services.AddAuthentication("either")
    .AddPolicyScheme("either", null, o => o.ForwardDefaultSelector = c =>
        c.Request.Headers.ContainsKey("Authorization") ? BearerTokenDefaults.AuthenticationScheme : CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    })
    .AddBearerToken(o =>
    {
        o.BearerTokenExpiration = TimeSpan.FromMinutes(settings.GetValue<double>("AccessTokenMinutes"));
        o.RefreshTokenExpiration = TimeSpan.FromDays(90);
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton(new PhotoStore(data));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/login", (Login login) =>
{
    if (!CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(login.Password), System.Text.Encoding.UTF8.GetBytes(password)))
        return Results.Unauthorized();

    var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "tester")], "test"));
    return login.UseCookie
        ? Results.SignIn(user, new() { IsPersistent = true }, CookieAuthenticationDefaults.AuthenticationScheme)
        : Results.SignIn(user, authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
});

app.MapPost("/api/refresh", (Refresh refresh, IOptionsMonitor<BearerTokenOptions> options, TimeProvider time) =>
{
    var ticket = options.Get(BearerTokenDefaults.AuthenticationScheme).RefreshTokenProtector.Unprotect(refresh.RefreshToken);
    return ticket?.Properties.ExpiresUtc > time.GetUtcNow()
        ? Results.SignIn(ticket.Principal, authenticationScheme: BearerTokenDefaults.AuthenticationScheme)
        : Results.Unauthorized();
});

var photos = app.MapGroup("/api/photos").RequireAuthorization();
photos.MapGet("", (PhotoStore store) => store.All());
photos.MapGet("/{id:guid}", (Guid id, bool? small, PhotoStore store) =>
{
    var path = store.PathOf(id, small ?? false);
    return File.Exists(path) ? Results.File(path, small == true ? "image/jpeg" : "application/octet-stream") : Results.NotFound();
});
photos.MapPost("", async (IFormFile file, HttpRequest request, PhotoStore store) =>
{
    if (!Guid.TryParse(request.Form["uploadId"], out var uploadId)) return Results.BadRequest("uploadId is missing");
    if (file.Length > 25_000_000) return Results.BadRequest("The photo is larger than 25 MB");
    await using var stream = file.OpenReadStream();
    try { return Results.Ok(await store.Add(uploadId, stream)); }
    catch (MagickException) { return Results.BadRequest("This file is not a photo the server can read"); }
}).DisableAntiforgery();

if (Directory.Exists(web))
{
    var files = new PhysicalFileProvider(web);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = files, ServeUnknownFileTypes = true });
}

app.Run();

record Login(string Password, bool UseCookie);
record Refresh(string RefreshToken);
record Photo(Guid Id, Guid UploadId, string Hash, uint Width, uint Height);
record AddResult(Photo Photo, string Outcome);

class PhotoStore(string folder)
{
    const uint MaxSide = 12_000;
    readonly SemaphoreSlim _lock = new(1, 1);
    readonly string _index = Path.Combine(folder, "photos.json");
    readonly List<Photo> _photos = File.Exists(Path.Combine(folder, "photos.json"))
        ? JsonSerializer.Deserialize<List<Photo>>(File.ReadAllText(Path.Combine(folder, "photos.json")))!
        : [];

    public string PathOf(Guid id, bool small) => Path.Combine(folder, small ? "small" : "original", id.ToString());

    public Photo[] All() { lock (_photos) return [.. _photos]; }

    public async Task<AddResult> Add(Guid uploadId, Stream stream)
    {
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        var bytes = memory.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        await _lock.WaitAsync();
        try
        {
            // A retry after a lost answer has the same upload id.
            if (All().FirstOrDefault(p => p.UploadId == uploadId) is { } retried) return new(retried, "retry");
            if (All().FirstOrDefault(p => p.Hash == hash) is { } same) return new(same, "duplicate");

            var info = new MagickImageInfo(bytes);
            if (info.Width > MaxSide || info.Height > MaxSide) throw new MagickImageErrorException("Too large");

            var photo = new Photo(Guid.NewGuid(), uploadId, hash, info.Width, info.Height);
            using (var image = new MagickImage(bytes))
            {
                image.AutoOrient();
                image.Resize(new MagickGeometry(600, 600) { Greater = true });
                image.Strip();
                image.Quality = 80;
                await image.WriteAsync(PathOf(photo.Id, true), MagickFormat.Jpeg);
            }
            await File.WriteAllBytesAsync(PathOf(photo.Id, false), bytes);
            lock (_photos) _photos.Add(photo);
            await File.WriteAllTextAsync(_index, JsonSerializer.Serialize(All()));
            return new(photo, "added");
        }
        finally { _lock.Release(); }
    }
}
