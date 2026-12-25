using System.Text.RegularExpressions;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using IPNetwork = System.Net.IPNetwork;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>Hosts the website from wwwroot. That folder only exists in the Docker image.</summary>
public static partial class Website
{
    // A file with a hash in its name gets another name when it changes.
    [GeneratedRegex(@"[.-][0-9a-f]{32}\.")]
    private static partial Regex HashInName { get; }

    private static readonly StaticFileOptions Files = new()
    {
        OnPrepareResponse = context => context.Context.Response.Headers.CacheControl =
            HashInName.IsMatch(context.File.Name) ? "public, max-age=31536000, immutable" : "no-cache",
    };

    public static void AddWebsite(this WebApplicationBuilder builder)
    {
        // A proxy such as Caddy or nginx handles https and tells the server about it. Then the login cookie is only sent over https.
        // This is only believed from private networks. The visitor's address and the host name aren't used, so they stay out.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            foreach (var network in (string[])["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "fc00::/7"])
                o.KnownIPNetworks.Add(IPNetwork.Parse(network));
        });

        // Compressing secrets over https can leak them, so only the website's files are compressed, never the API.
        builder.Services.AddResponseCompression(o =>
        {
            o.EnableForHttps = true;
            o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Append("font/ttf");
        });
    }

    public static void UseWebsite(this WebApplication app)
    {
        app.UseForwardedHeaders();

        // Without this, a wrong API address would answer with the website.
        app.MapFallback("/api/{**path}", () => Results.NotFound());

        if (!app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists) return;
        app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), files => files.UseResponseCompression());
        app.UseStaticFiles(Files);
        // The app decides what to show at addresses like /login, so they all get the same page.
        app.MapFallbackToFile("index.html", Files);
    }
}
