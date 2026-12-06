using System.Windows;
using System.Windows.Threading;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Widgets.Attributes;
using TaskbarIsland.Widgets.Base;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.BuiltIn.Clock;

[ExportWidget("clock", "Clock", Order = 0, ShowInDock = true, ShowInIsland = true, IslandTab = false)]
public sealed class ClockWidget : WidgetBase, ICompactWidget
{
    private readonly DispatcherTimer _timer;
    private ClockWidgetViewModel? _viewModel;

    public override string Id => "clock";
    public override string DisplayName => "Clock";
    public override WidgetSize DesiredSize => WidgetSize.Small;

    public ClockWidget(ILogger<ClockWidget> logger) : base(logger)
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += OnTimerTick;
    }

    protected override async Task OnInitializedAsync()
    {
        _viewModel = new ClockWidgetViewModel(Config);
        Config.PropertyChanged += OnConfigChanged;
        _timer.Start();
        UpdateTime();
        await Task.CompletedTask;
    }

    private void OnConfigChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppConfig.Widgets) || e.PropertyName == nameof(WidgetsConfig.Clock))
        {
            _viewModel?.UpdateConfig(Config.Current.Widgets.Clock);
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        UpdateTime();
    }

    private void UpdateTime()
    {
        if (_viewModel != null)
        {
            _viewModel.CurrentTime = DateTime.Now;
        }
    }

    public override UIElement CreateView()
    {
        var view = new ClockWidgetView
        {
            DataContext = _viewModel
        };
        return view;
    }

    public UIElement CreateCompactView()
    {
        var view = new ClockCompactView
        {
            DataContext = _viewModel
        };
        return view;
    }

    public override void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        Config.PropertyChanged -= OnConfigChanged;
        _viewModel = null;
        base.Dispose();
    }
}