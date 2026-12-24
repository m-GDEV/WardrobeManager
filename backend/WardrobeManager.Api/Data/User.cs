using Microsoft.AspNetCore.Identity;

namespace WardrobeManager.Api.Data;

public class User : IdentityUser<Guid>
{
    public const int NameMaxLength = 100;

    public required string Name { get; set; }
    public DateTime CreatedAt { get; init; }
}
