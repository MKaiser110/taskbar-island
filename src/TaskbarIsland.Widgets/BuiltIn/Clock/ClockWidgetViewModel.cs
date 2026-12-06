using System.ComponentModel;
using System.Runtime.CompilerServices;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Widgets.BuiltIn.Clock;

public sealed class ClockWidgetViewModel : INotifyPropertyChanged
{
    private readonly IConfigService _configService;
    private ClockWidgetConfig _config;
    private DateTime _currentTime = DateTime.Now;

    public ClockWidgetViewModel(IConfigService configService)
    {
        _configService = configService;
        _config = configService.Current.Widgets.Clock;
    }

    public DateTime CurrentTime
    {
        get => _currentTime;
        set
        {
            _currentTime = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FormattedTime));
            OnPropertyChanged(nameof(FormattedDate));
        }
    }

    public string FormattedTime => FormatTime(_currentTime);
    public string FormattedDate => _currentTime.ToString("ddd, MMM d", GetCulture());

    public void UpdateConfig(ClockWidgetConfig config)
    {
        _config = config;
        OnPropertyChanged(nameof(FormattedTime));
        OnPropertyChanged(nameof(FormattedDate));
    }

    private string FormatTime(DateTime time)
    {
        if (!string.IsNullOrWhiteSpace(_config.CustomFormat))
        {
            try
            {
                return time.ToString(_config.CustomFormat, GetCulture());
            }
            catch
            {
            }
        }

        var format = _config.Use24HourFormat ? "HH:mm" : "hh:mm tt";
        if (_config.ShowSeconds)
        {
            format += _config.Use24HourFormat ? ":ss" : ":ss tt";
        }

        return time.ToString(format, GetCulture());
    }

    private System.Globalization.CultureInfo GetCulture()
    {
        try
        {
            return string.IsNullOrWhiteSpace(_config.TimeZoneId)
                ? System.Globalization.CultureInfo.CurrentCulture
                : System.Globalization.CultureInfo.GetCultureInfo(_config.TimeZoneId);
        }
        catch
        {
            return System.Globalization.CultureInfo.CurrentCulture;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}