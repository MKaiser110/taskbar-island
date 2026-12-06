using TaskbarIsland.Calendar.Models;

namespace TaskbarIsland.Calendar.Interfaces;

public interface ICalendarService
{
    Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(DateRange range, CancellationToken cancellationToken = default);
    Task SyncAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CalendarAccount>> GetAccountsAsync();
    event Action<CalendarSyncResult>? SyncCompleted;
}

public sealed record DateRange(DateTime Start, DateTime End)
{
    public static DateRange FromDays(int pastDays, int futureDays)
    {
        var now = DateTime.Now;
        return new DateRange(now.AddDays(-pastDays), now.AddDays(futureDays));
    }

    public TimeSpan Duration => End - Start;
}

public sealed record CalendarSyncResult
{
    public required string AccountId { get; init; }
    public bool Success { get; init; }
    public int EventsLoaded { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime SyncTime { get; init; } = DateTime.UtcNow;
}