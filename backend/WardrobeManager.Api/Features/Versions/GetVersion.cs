using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Versions;

public record ServerVersion(int Current, int OldestSupported);

/// <summary>Always answers, so any app can find out whether it fits this server.</summary>
public static class GetVersion
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet(ApiVersion.Address, () => new ServerVersion(ApiVersion.Current, ApiVersion.OldestSupported));
}
