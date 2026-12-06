using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

using TaskbarIsland.Calendar.Models;

namespace TaskbarIsland.Widgets.BuiltIn.Calendar;

public partial class MonthCalendarView : UserControl
{
    public MonthCalendarView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is CalendarWidgetViewModel vm)
        {
            vm.PropertyChanged += OnViewModelPropertyChanged;
            UpdateCalendar(vm.SelectedDate);
        }

        if (e.OldValue is CalendarWidgetViewModel oldVm)
        {
            oldVm.PropertyChanged -= OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CalendarWidgetViewModel.SelectedDate) &&
            sender is CalendarWidgetViewModel vm)
        {
            UpdateCalendar(vm.SelectedDate);
        }
    }

    private void UpdateCalendar(DateTime date)
    {
        var calendar = BuildCalendar(date);
        var vm = (CalendarWidgetViewModel)DataContext!;

        vm.DayHeaders = GetDayHeaders();
        vm.CalendarWeeks = calendar;
    }

    private List<string> GetDayHeaders()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var firstDayOfWeek = (int)culture.DateTimeFormat.FirstDayOfWeek;
        var headers = new List<string>();

        for (int i = 0; i < 7; i++)
        {
            var day = (firstDayOfWeek + i) % 7;
            headers.Add(culture.DateTimeFormat.GetShortestDayName((DayOfWeek)day));
        }

        return headers;
    }

    private List<CalendarWeek> BuildCalendar(DateTime date)
    {
        var vm = (CalendarWidgetViewModel)DataContext!;
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var firstDayOfWeek = culture.DateTimeFormat.FirstDayOfWeek;

        var firstOfMonth = new DateTime(date.Year, date.Month, 1);
        var daysInMonth = DateTime.DaysInMonth(date.Year, date.Month);

        var startDate = firstOfMonth.AddDays(-((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7);
        var weeks = new List<CalendarWeek>();

        var today = DateTime.Today;

        for (int week = 0; week < 6; week++)
        {
            var weekDays = new List<CalendarDay>();

            for (int day = 0; day < 7; day++)
            {
                var currentDate = startDate.AddDays(week * 7 + day);
                var isCurrentMonth = currentDate.Month == date.Month;
                var isToday = currentDate.Date == today;
                var isSelected = currentDate.Date == vm.SelectedDate.Date;

                var dayEvents = vm.Events
                    .Where(e => e.Start.Date <= currentDate.Date && e.End.Date >= currentDate.Date)
                    .ToList();

                weekDays.Add(new CalendarDay
                {
                    Day = currentDate.Day,
                    Date = currentDate,
                    IsCurrentMonth = isCurrentMonth,
                    IsToday = isToday,
                    IsSelected = isSelected,
                    HasEvents = dayEvents.Count > 0,
                    EventColor = dayEvents.Count > 0 ? dayEvents[0].Color ?? "#0078D4" : null,
                    FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isCurrentMonth ? "WidgetTextBrush" : "WidgetDisabledBrush",
                    ToolTip = dayEvents.Count > 0
                        ? string.Join("\n", dayEvents.Select(e => $"{e.Start:HH:mm} {e.Title}"))
                        : null
                });
            }

            weeks.Add(new CalendarWeek { Days = weekDays });
        }

        return weeks;
    }
}

public sealed class CalendarWeek
{
    public required List<CalendarDay> Days { get; init; }
}

public sealed class CalendarDay : INotifyPropertyChanged
{
    public int Day { get; init; }
    public DateTime Date { get; init; }
    public bool IsCurrentMonth { get; init; }
    public bool IsToday { get; init; }
    public bool IsSelected { get; init; }
    public bool HasEvents { get; init; }
    public string? EventColor { get; init; }
    public FontWeight FontWeight { get; init; }
    public string Foreground { get; init; } = "WidgetTextBrush";
    public string? ToolTip { get; init; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}