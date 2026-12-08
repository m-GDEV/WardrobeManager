using Blazing.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Presentation.ViewModels.Pages;

[ViewModelDefinition(Lifetime = ServiceLifetime.Scoped)]
public partial class DiagnosticsViewModel(
    IApiService apiService,
    INotificationService notificationService
)
    : ViewModelBase
{
    [ObservableProperty] private List<LogDTO>? _exceptionLogs;

    public override async Task OnInitializedAsync()
    {
        await FetchExceptionLogs();
    }

    public async Task FetchExceptionLogs()
    {
        try
        {
            ExceptionLogs = await apiService.GetExceptionLogsAsync();
        }
        catch (Exception ex)
        {
            notificationService.AddNotification($"Could not load error logs: {ex.Message}", NotificationType.Error);
        }
    }

    // Plain-text dump of the visible entries, so the user can paste it
    // straight into a message. Newest first, same order as the page.
    public string BuildCopyText()
    {
        if (ExceptionLogs == null || ExceptionLogs.Count == 0)
        {
            return "No error logs.";
        }

        return string.Join("\n\n", ExceptionLogs.Select(log =>
            $"[{log.Created:yyyy-MM-dd HH:mm:ss} UTC] {log.Type} ({log.Origin})\n{log.Title}\n{log.Description}"));
    }
}
