using System.Reflection;

namespace WardrobeManager.Shared;

// Reports the version baked into this assembly at build time (the release
// tag passed as /p:InformationalVersion). Both the API and the frontend use
// it, so each reports its own image's version. The build also appends the
// commit hash as build metadata ("v0.1.2+<sha>"); Normalize drops that, so
// only the release tag is compared and shown.
public static class AppVersion
{
    public static string Current =>
        Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? "dev";

    public static string? Normalize(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return null;
        }
        string trimmed = version.Trim().TrimStart('v');
        int metadataIndex = trimmed.IndexOf('+');
        return metadataIndex >= 0 ? trimmed[..metadataIndex] : trimmed;
    }

    public static bool Matches(string? clientVersion, string? serverVersion)
    {
        string? client = Normalize(clientVersion);
        string? server = Normalize(serverVersion);
        if (client is null || server is null)
        {
            return true;
        }
        return string.Equals(client, server, StringComparison.Ordinal);
    }
}
