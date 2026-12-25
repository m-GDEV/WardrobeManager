using WardrobeManager.Api.Features.Account;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Photos;
using WardrobeManager.Api.Features.Versions;
using WardrobeManager.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddDatabase();
builder.AddLogin();
builder.AddApiDescription();
builder.AddWebsite();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// While developing, the website runs on its own port. Otherwise the server hosts it.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("http://localhost:8081").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
await app.UpgradeDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseWebsite();
if (app.Environment.IsDevelopment()) app.UseCors();
app.UseVersionCheck();
app.UseAuthentication();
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
UploadPhoto.Map(api);
GetPhoto.Map(api);
GetItems.Map(api);

app.Run();
