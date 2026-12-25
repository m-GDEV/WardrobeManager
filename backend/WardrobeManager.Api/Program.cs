using WardrobeManager.Api.Features.Account;
using WardrobeManager.Api.Features.Backgrounds;
using WardrobeManager.Api.Features.Combinations;
using WardrobeManager.Api.Features.Export;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Lists;
using WardrobeManager.Api.Features.Outfits;
using WardrobeManager.Api.Features.Photos;
using WardrobeManager.Api.Features.Plans;
using WardrobeManager.Api.Features.Problems;
using WardrobeManager.Api.Features.Updates;
using WardrobeManager.Api.Features.Versions;
using WardrobeManager.Api.Infrastructure;

var isPasswordReset = args is [ResetPassword.Command];

var builder = WebApplication.CreateBuilder(args);
// Otherwise the new password gets lost between log lines.
if (isPasswordReset) builder.Logging.ClearProviders();
builder.AddDatabase();
builder.AddLogin();
builder.AddApiDescription();
builder.AddWebsite();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ProblemLog>();
builder.Services.AddSingleton<ILoggerProvider>(services => services.GetRequiredService<ProblemLog>());
builder.Services.AddHostedService<ProblemWriter>();
builder.Services.AddSingleton<UpdateCheck>();
builder.Services.AddHostedService(services => services.GetRequiredService<UpdateCheck>());
builder.Services.AddHttpClient(UpdateCheck.Client, client =>
{
    client.BaseAddress = new Uri(builder.Configuration["UpdateAddress"] ?? UpdateCheck.DefaultAddress);
    client.Timeout = TimeSpan.FromSeconds(15);
    // GitHub refuses requests without a name.
    client.DefaultRequestHeaders.Add("User-Agent", "WardrobeManager");
});
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// While developing, the website runs on its own port. Otherwise the server hosts it.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("http://localhost:8081").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();

// Runs next to the server that's already running, so it must not upgrade the database or clean up unfinished uploads.
if (isPasswordReset) return await ResetPassword.RunAsync(app.Services, Console.Out);

await app.UpgradeDatabaseAsync();
app.Services.GetRequiredService<PhotoStore>();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseWebsite();
if (app.Environment.IsDevelopment()) app.UseCors();
app.UseVersionCheck();
app.UseAuthentication();
app.UseLoginCheck();
app.UseAuthorization();

app.MapHealthChecks("/health");
if (app.Environment.IsDevelopment()) app.MapOpenApi();
GetVersion.Map(app);

// Every endpoint in here needs a login unless it says otherwise.
var api = app.MapGroup("/api").RequireAuthorization();
SetUp.Map(api);
LogIn.Map(api);
RefreshLogin.Map(api);
LogOut.Map(api);
GetMe.Map(api);
ChangeName.Map(api);
ChangePassword.Map(api);
FinishTutorial.Map(api);
UploadPhoto.Map(api);
GetPhoto.Map(api);
ArrangePhotos.Map(api);
SuggestColours.Map(api);
ChangeBackground.Map(api);
GetItems.Map(api);
GetItem.Map(api);
UpdateItem.Map(api);
SortItems.Map(api);
FavouriteItem.Map(api);
BuyItem.Map(api);
DeleteItem.Map(api);
GetLists.Map(api);
GetOutfits.Map(api);
SaveOutfit.Map(api);
GetPlans.Map(api);
ChangePlan.Map(api);
Combinations.Map(api);
ExportCloset.Map(api);
Categories.Map(api);
Colours.Map(api);
Seasons.Map(api);
Sizes.Map(api);
Problems.Map(api);
Updates.Map(api);

await app.RunAsync();
return 0;
