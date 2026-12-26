using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.OpenApi;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>
/// Apps and servers get updated at different times. The app sends the version it was built for with every request,
/// and gets refused only when the two can't work together.
/// </summary>
public static class ApiVersion
{
    /// <summary>Raise this when the API changes in any way.</summary>
    public const int Current = 18;

    /// <summary>Raise this to <see cref="Current"/> when a change breaks older apps.</summary>
    public const int OldestSupported = 2;

    public const string Header = "Api-Version";
    public const string Address = "/api/version";

    /// <summary>Describes the API in a file, which the app's types and version are generated from.</summary>
    public static void AddApiDescription(this WebApplicationBuilder builder)
    {
        // By default numbers may also arrive as text, which would make every number in the app "number or string".
        // A fixed choice travels as its name, because numbers would change meaning when someone reorders the list.
        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        });

        builder.Services.AddOpenApi(options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
            options.AddSchemaTransformer(InputRules.Describe);
            options.AddDocumentTransformer((description, _, _) =>
            {
                description.Info = new OpenApiInfo { Title = "Wardrobe Manager", Version = Current.ToString() };
                description.Servers = [];
                description.AddExtension("x-oldest-supported", new JsonNodeExtension(JsonValue.Create(OldestSupported)));
                return Task.CompletedTask;
            });
        });
    }

    /// <summary>Runs before the request is read, because an app that doesn't fit may send something unreadable.</summary>
    public static void UseVersionCheck(this WebApplication app) => app.Use(async (context, next) =>
    {
        // Without a version it's not the app asking, but for example a browser loading a photo.
        var sent = context.Request.Headers[Header].ToString();
        if (sent == "" || !context.Request.Path.StartsWithSegments("/api") || context.Request.Path == Address)
        {
            await next();
            return;
        }

        var problem = !int.TryParse(sent, out var version) ? Results.Problem($"{Header} has to be a number.", statusCode: StatusCodes.Status400BadRequest)
            : version < OldestSupported ? Refuse("This app is too old for the server. Update the app.")
            : version > Current ? Refuse("This server is too old for the app. Update the server.")
            : null;
        await (problem?.ExecuteAsync(context) ?? next());
    });

    private static IResult Refuse(string reason) => Results.Problem(reason, statusCode: StatusCodes.Status426UpgradeRequired,
        extensions: new Dictionary<string, object?> { ["current"] = Current, ["oldestSupported"] = OldestSupported });
}
