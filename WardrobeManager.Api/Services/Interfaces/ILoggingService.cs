#region

using WardrobeManager.Api.Database.Entities;

#endregion

namespace WardrobeManager.Api.Services.Interfaces;
public interface ILoggingService
{
    Task CreateDatabaseAndConsoleLog(Log log);

    // The most recent uncaught exceptions, newest first, capped so a
    // runaway log table cannot flood the diagnostics page.
    Task<List<Log>> GetRecentExceptionsAsync();
}
