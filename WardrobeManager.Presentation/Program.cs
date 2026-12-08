#region

using Blazing.Mvvm;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Sysinfocus.AspNetCore.Components;
using WardrobeManager.Presentation;
using WardrobeManager.Presentation.Components.Shared;
using WardrobeManager.Presentation.Identity;
using WardrobeManager.Presentation.Services;
using WardrobeManager.Presentation.Services.Implementation;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.Services;
using WardrobeManager.Shared.StaticResources;

#endregion

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Blazor WASM apps cannot read environment variables as they are not executed on the server
// Configuration is setup by default to read from (in order of precedence) Environment Variables, appsettings.json
// https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-8.0
string BackendUrl = builder.Configuration["WM_BACKEND_URL"] ?? throw new Exception("WM_BACKEND_URL: configuration value not set");

// Refuse to load the app when the frontend and the server are different
// releases. A server that cannot be reached is not a mismatch, so the app
// loads and fails the way it already does when the API is down.
VersionCheckResult versionCheck;
using (var versionClient = new HttpClient { BaseAddress = new Uri(BackendUrl), Timeout = TimeSpan.FromSeconds(10) })
{
    versionCheck = await VersionGate.CheckAsync(versionClient);
}
builder.Services.AddSingleton(versionCheck);

if (versionCheck.Mismatched)
{
    builder.RootComponents.Add<VersionMismatch>("#app");
}
else
{
    builder.RootComponents.Add<App>("#app");
}
builder.RootComponents.Add<HeadOutlet>("head::after");

// Kind of like HttpClient middleware that adds a cookie to the request 
builder.Services.AddTransient<CustomHttpMessageHandler>();

// Setup authorization
builder.Services.AddAuthorizationCore();

// Custom service you can use to perform auth actions (login, logout, etc)
builder.Services.AddScoped<AuthenticationStateProvider, CookieAuthenticationStateProvider>();

// I think this associates the interface of the previous Service with the default AuthenticationStateProvider
builder.Services.AddScoped(sp => (IAccountManagement)sp.GetRequiredService<AuthenticationStateProvider>());

// set base address for default host
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(BackendUrl) });

// configure client for auth interactions
builder.Services.AddHttpClient("Auth", opt => 
        opt.BaseAddress = new Uri(BackendUrl))
    .AddHttpMessageHandler<CustomHttpMessageHandler>();

// My Services
builder.Services.AddScoped<IApiService, ApiService>(sp => new ApiService(BackendUrl, sp.GetRequiredService<IHttpClientFactory>()));
builder.Services.AddSingleton<INotificationService, NotificationService>();
builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddScoped<IMiscMethods, MiscMethods>();

// Libraries
builder.Services.AddSysinfocus();
builder.Services.AddMvvm(options =>
{
    options.HostingModelType = BlazorHostingModelType.WebAssembly;
});


await builder.Build().RunAsync();
