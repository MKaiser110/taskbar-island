namespace TaskbarIsland.Calendar.Models;

public sealed record CalendarEvent
{
    public required string Id { get; init; }
    public required string AccountId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required DateTime Start { get; init; }
    public required DateTime End { get; init; }
    public bool IsAllDay { get; init; }
    public string? Location { get; init; }
    public string? Color { get; init; }
    public bool IsRecurring { get; init; }
    public string? RecurrenceRule { get; init; }
    public string? CalendarId { get; init; }

    public TimeSpan Duration => End - Start;
    public bool IsMultiDay => Start.Date != End.Date || IsAllDay;
    public bool IsToday => DateTime.Today >= Start.Date && DateTime.Today <= End.Date;
}

public sealed record CalendarAccount
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Url { get; init; }
    public required string Username { get; init; }
    public string? Color { get; init; }
    public bool IsEnabled { get; init; }
    public bool ReadOnly { get; init; }
    public int PastDaysToLoad { get; init; }
    public int FutureDaysToLoad { get; init; }
}