using System.Windows;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Calendar.Interfaces;
using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Widgets.Attributes;
using TaskbarIsland.Widgets.Base;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.BuiltIn.Calendar;

[ExportWidget("calendar", "Calendar", Order = 1, ShowInDock = true, ShowInIsland = true, IslandTab = true, TabOrder = 1)]
public sealed class CalendarWidget : WidgetBase, ICompactWidget
{
    private readonly ICalendarService _calendarService;
    private CalendarWidgetViewModel? _viewModel;

    public override string Id => "calendar";
    public override string DisplayName => "Calendar";
    public override WidgetSize DesiredSize => WidgetSize.Medium;

    public CalendarWidget(
        ILogger<CalendarWidget> logger,
        ICalendarService calendarService) : base(logger)
    {
        _calendarService = calendarService;
    }

    protected override async Task OnInitializedAsync()
    {
        _viewModel = new CalendarWidgetViewModel(_calendarService, Config);
        Config.PropertyChanged += OnConfigChanged;
        _calendarService.SyncCompleted += OnSyncCompleted;

        if (Config.Current.Widgets.Calendar.Enabled)
        {
            await RefreshEventsAsync();
        }

        await Task.CompletedTask;
    }

    private void OnConfigChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppConfig.Widgets) || e.PropertyName == nameof(WidgetsConfig.Calendar))
        {
            _viewModel?.UpdateConfig(Config.Current.Widgets.Calendar);
        }
    }

    private void OnSyncCompleted(CalendarSyncResult result)
    {
        if (result.Success)
        {
            _ = RefreshEventsAsync();
        }
    }

    private async Task RefreshEventsAsync()
    {
        try
        {
            var range = DateRange.FromDays(
                Config.Current.Widgets.Calendar.MonthsToLoad * 30,
                Config.Current.Widgets.Calendar.MonthsToLoad * 30);

            var events = await _calendarService.GetEventsAsync(range);
            _viewModel?.UpdateEvents(events);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh calendar events");
        }
    }

    public override UIElement CreateView()
    {
        var view = new CalendarWidgetView
        {
            DataContext = _viewModel
        };
        return view;
    }

    public UIElement CreateCompactView()
    {
        var view = new CalendarCompactView
        {
            DataContext = _viewModel
        };
        return view;
    }

    public override async Task OnActivateAsync()
    {
        await RefreshEventsAsync();
    }

    public override void Dispose()
    {
        _calendarService.SyncCompleted -= OnSyncCompleted;
        Config.PropertyChanged -= OnConfigChanged;
        _viewModel = null;
        base.Dispose();
    }
}