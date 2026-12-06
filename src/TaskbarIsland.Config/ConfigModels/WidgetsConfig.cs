using System.ComponentModel.DataAnnotations;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record WidgetsConfig
{
    public ClockWidgetConfig Clock { get; init; } = new();
    public CalendarWidgetConfig Calendar { get; init; } = new();
    public MediaWidgetConfig Media { get; init; } = new();
    public BluetoothWidgetConfig Bluetooth { get; init; } = new();
    public TimerWidgetConfig Timer { get; init; } = new();
    public ScreenshotWidgetConfig Screenshot { get; init; } = new();
}

public sealed record ClockWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public bool ShowSeconds { get; init; } = false;
    public bool Use24HourFormat { get; init; } = true;
    public string? CustomFormat { get; init; }
    public string? TimeZoneId { get; init; }
    public int Order { get; init; } = 0;
    public bool ShowInDock { get; init; } = true;
    public bool ShowInIsland { get; init; } = true;
}

public sealed record CalendarWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public int SyncIntervalMinutes { get; init; } = 15;
    public int MonthsToLoad { get; init; } = 3;
    public bool ShowWeekNumbers { get; init; } = true;
    public bool HighlightToday { get; init; } = true;
    public string? DefaultCalendarColor { get; init; } = "#0078D4";
    public int Order { get; init; } = 1;
    public bool ShowInDock { get; init; } = true;
    public bool ShowInIsland { get; init; } = true;
}

public sealed record MediaWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public bool AutoSwitchSession { get; init; } = true;
    public bool ShowCoverArt { get; init; } = true;
    public bool ShowProgressBar { get; init; } = true;
    public bool ShowVolumeSlider { get; init; } = true;
    public int Order { get; init; } = 2;
    public bool ShowInDock { get; init; } = false;
    public bool ShowInIsland { get; init; } = true;
}

public sealed record BluetoothWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public bool ShowBattery { get; init; } = true;
    public int ScanIntervalSeconds { get; init; } = 30;
    public int Order { get; init; } = 3;
    public bool ShowInDock { get; init; } = false;
    public bool ShowInIsland { get; init; } = true;
}

public sealed record TimerWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public List<int> PresetMinutes { get; init; } = [5, 10, 15, 25, 45, 60];
    public string? AlarmSoundPath { get; init; }
    public bool PlaySystemSound { get; init; } = true;
    public int Order { get; init; } = 4;
    public bool ShowInDock { get; init; } = false;
    public bool ShowInIsland { get; init; } = true;
}

public sealed record ScreenshotWidgetConfig
{
    public bool Enabled { get; init; } = true;
    public bool SaveToFile { get; init; } = true;
    public bool CopyToClipboard { get; init; } = true;
    public bool ShowToast { get; init; } = true;
    public string? SaveDirectory { get; init; }
    public int Order { get; init; } = 5;
    public bool ShowInDock { get; init; } = false;
    public bool ShowInIsland { get; init; } = true;
}