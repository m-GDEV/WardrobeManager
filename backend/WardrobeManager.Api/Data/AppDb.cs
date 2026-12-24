using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace WardrobeManager.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : IdentityUserContext<User, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        // SQLite ignores maximum lengths, so the database needs its own check.
        model.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(User.NameMaxLength);
            user.ToTable("User", t => t.HasCheckConstraint("CK_User_Name", $"length(trim(Name)) BETWEEN 1 AND {User.NameMaxLength}"));
        });

        // Identity's login code expects these three, even though they stay empty for now.
        model.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
        model.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        model.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
    }
}
