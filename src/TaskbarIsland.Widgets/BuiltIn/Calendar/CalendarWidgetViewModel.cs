using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

using TaskbarIsland.Calendar.Interfaces;
using TaskbarIsland.Calendar.Models;
using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Widgets.BuiltIn.Calendar;

public sealed class CalendarWidgetViewModel : INotifyPropertyChanged
{
    private readonly ICalendarService _calendarService;
    private readonly IConfigService _configService;
    private CalendarWidgetConfig _config;
    private ObservableCollection<CalendarEvent> _events = [];
    private ObservableCollection<CalendarEvent> _todayEvents = [];
    private DateTime _selectedDate = DateTime.Today;
    private bool _isLoading;
    private List<string> _dayHeaders = [];
    private List<CalendarWeek> _calendarWeeks = [];

    public CalendarWidgetViewModel(ICalendarService calendarService, IConfigService configService)
    {
        _calendarService = calendarService;
        _configService = configService;
        _config = configService.Current.Widgets.Calendar;

        PreviousMonthCommand = new RelayCommand(_ => PreviousMonth());
        NextMonthCommand = new RelayCommand(_ => NextMonth());
        GoToTodayCommand = new RelayCommand(_ => GoToToday());
    }

    public ObservableCollection<CalendarEvent> Events
    {
        get => _events;
        private set
        {
            _events = value;
            OnPropertyChanged();
            UpdateTodayEvents();
        }
    }

    public ObservableCollection<CalendarEvent> TodayEvents
    {
        get => _todayEvents;
        private set
        {
            _todayEvents = value;
            OnPropertyChanged();
        }
    }

    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            _selectedDate = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedDateDisplay));
            UpdateTodayEvents();
        }
    }

    public string SelectedDateDisplay => _selectedDate.ToString("MMMM yyyy", System.Globalization.CultureInfo.CurrentCulture);

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            _isLoading = value;
            OnPropertyChanged();
        }
    }

    public bool ShowWeekNumbers => _config.ShowWeekNumbers;
    public bool HighlightToday => _config.HighlightToday;

    public List<string> DayHeaders
    {
        get => _dayHeaders;
        set
        {
            _dayHeaders = value;
            OnPropertyChanged();
        }
    }

    public List<CalendarWeek> CalendarWeeks
    {
        get => _calendarWeeks;
        set
        {
            _calendarWeeks = value;
            OnPropertyChanged();
        }
    }

    public ICommand PreviousMonthCommand { get; }
    public ICommand NextMonthCommand { get; }
    public ICommand GoToTodayCommand { get; }

    public void UpdateConfig(CalendarWidgetConfig config)
    {
        _config = config;
        OnPropertyChanged(nameof(ShowWeekNumbers));
        OnPropertyChanged(nameof(HighlightToday));
    }

    public void UpdateEvents(IReadOnlyList<CalendarEvent> events)
    {
        Events = new ObservableCollection<CalendarEvent>(events.OrderBy(e => e.Start));
    }

    private void UpdateTodayEvents()
    {
        var todayEvents = Events
            .Where(e => e.IsToday || (e.Start.Date <= _selectedDate && e.End.Date >= _selectedDate))
            .OrderBy(e => e.Start)
            .ToList();

        TodayEvents = new ObservableCollection<CalendarEvent>(todayEvents);
    }

    public async Task RefreshAsync()
    {
        IsLoading = true;
        try
        {
            var range = DateRange.FromDays(_config.MonthsToLoad * 30, _config.MonthsToLoad * 30);
            var events = await _calendarService.GetEventsAsync(range);
            UpdateEvents(events);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Calendar refresh error: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void PreviousMonth()
    {
        SelectedDate = SelectedDate.AddMonths(-1);
    }

    private void NextMonth()
    {
        SelectedDate = SelectedDate.AddMonths(1);
    }

    private void GoToToday()
    {
        SelectedDate = DateTime.Today;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

#pragma warning disable CS0067
    private sealed class RelayCommand(Action<object?> execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute(parameter);
    }
#pragma warning restore CS0067
}