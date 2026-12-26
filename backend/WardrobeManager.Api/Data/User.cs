using Microsoft.AspNetCore.Identity;

namespace WardrobeManager.Api.Data;

public class User : IdentityUser<Guid>
{
    public const int NameMaxLength = 100;

    public required string Name { get; set; }
    public DateTime CreatedAt { get; init; }

    /// <summary>What the switch for new photos starts with.</summary>
    public bool RemoveBackgroundsByDefault { get; set; }

    /// <summary>Lets the server ask GitHub for a newer release.</summary>
    public bool ChecksForUpdates { get; set; } = true;

    public bool HasSeenTutorial { get; set; }
}
