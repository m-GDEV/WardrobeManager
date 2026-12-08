using Blazing.Mvvm.ComponentModel;
using Blazing.Mvvm.Components;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.AspNetCore.Components.Web;
using Sysinfocus.AspNetCore.Components;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Presentation.ViewModels.Pages;

[ViewModelDefinition(Lifetime = ServiceLifetime.Scoped)]
public partial class MainLayoutViewModel(
    IMvvmNavigationManager navManager,
    IApiService apiService,
    Initialization sysinfocusComponentsinit,
    BrowserExtensions browserExtensions
)
    : ViewModelBase
{
    [ObservableProperty] public ErrorBoundary? _errorBoundary;

    public void HandleMainLayoutClickEvent()
    {
        sysinfocusComponentsinit.HandleMainLayoutClickEvent();
    }

    // Fire-and-forget: an uncaught frontend error is posted to the server
    // log so it shows up on the diagnostics page. A failure to report
    // must never break the page that is already showing the error, so the
    // failure is only noted in the browser console.
    public async Task ReportFrontendExceptionAsync(Exception ex)
    {
        try
        {
            await apiService.AddLog(new LogDTO
            {
                Title = ex.Message,
                Description = ex.ToString(),
                Type = LogType.UncaughtException,
                Origin = LogOrigin.Frontend,
                Created = DateTime.UtcNow
            });
        }
        catch (Exception reportEx)
        {
            Console.WriteLine($"Failed to report frontend exception: {reportEx.Message}");
        }
    }

    // This runs every time any page is (fully) reloaded (in the browser)
    public override async Task OnInitializedAsync()
    {
        var res = await apiService.DoesAdminUserExist();
        if (res is false)
        {
            navManager.NavigateTo<OnboardingViewModel>();
        }

        await base.OnInitializedAsync();
    }

    public override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await browserExtensions.SetToLocalStorage("theme", "dark");
            await sysinfocusComponentsinit.InitializeTheme();
        }
    }

    public override void OnParametersSet()
    {
        ErrorBoundary?.Recover();
    }
}