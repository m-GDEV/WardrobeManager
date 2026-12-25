using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>The website logs in with a cookie, and the phone app with tokens.</summary>
public static class Login
{
    public const string Cookie = "Identity.Application";
    public const string Token = "Identity.Bearer";
    private const string CookieOrToken = "CookieOrToken";

    public static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(90);

    public static void AddLogin(this WebApplicationBuilder builder)
    {
        builder.Services.AddIdentityCore<User>(o =>
            {
                o.User.RequireUniqueEmail = true;
                // Length matters more than symbols, which mostly make passwords harder to remember.
                o.Password = new PasswordOptions
                {
                    RequiredLength = 8,
                    RequireDigit = false,
                    RequireLowercase = false,
                    RequireUppercase = false,
                    RequireNonAlphanumeric = false,
                };
            })
            .AddEntityFrameworkStores<AppDb>()
            .AddSignInManager();

        var login = builder.Services.AddAuthentication(CookieOrToken)
            .AddPolicyScheme(CookieOrToken, null, o => o.ForwardDefaultSelector = context => SchemeOf(context.Request))
            .AddBearerToken(Token, o =>
            {
                o.BearerTokenExpiration = AccessTokenLifetime;
                o.RefreshTokenExpiration = RefreshTokenLifetime;
            });

        login.AddIdentityCookies(cookies => cookies.ApplicationCookie!.Configure(o =>
        {
            o.Cookie.Name = "wardrobe";
            o.ExpireTimeSpan = CookieLifetime;
            o.SlidingExpiration = true;
            o.Events.OnRedirectToLogin = context => Answer(context.Response, StatusCodes.Status401Unauthorized);
            o.Events.OnRedirectToAccessDenied = context => Answer(context.Response, StatusCodes.Status403Forbidden);
        }));

        builder.Services.AddAuthorization();
    }

    /// <summary>A new password has to end older logins right away. By themselves, they would keep working for up to 30 minutes.</summary>
    public static void UseLoginCheck(this WebApplication app) => app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var logins = context.RequestServices.GetRequiredService<SignInManager<User>>();
            if (await logins.ValidateSecurityStampAsync(context.User) is null) context.User = new ClaimsPrincipal(new ClaimsIdentity());
        }

        await next();
    });

    public static string SchemeOf(HttpRequest request) => request.Headers.ContainsKey("Authorization") ? Token : Cookie;

    public static Guid GetUserId(this ClaimsPrincipal login) => Guid.Parse(login.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static Task Answer(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
