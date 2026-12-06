using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

using Microsoft.Extensions.DependencyInjection;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Dock.Models;
using TaskbarIsland.Dock.Services;
using TaskbarIsland.Dock.ViewModels;

using SpringConfig = TaskbarIsland.Dock.Services.SpringConfig;

namespace TaskbarIsland.Dock.Views;

public partial class AppIconControl : UserControl
{
    private WpfAnimationService? _animationService;
    private DragDropService? _dragDropService;
    private readonly SpringConfig _springConfig = new();
    private double _iconSize = 48;
    private double _zoomFactor = 1.5;

    public AppIconControl()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ResolveServices();
        if (DataContext is DockAppItem item)
        {
            _iconSize = item.IsPinned ? 48 : 44;
            UpdateIconSize();
        }
    }

    private void ResolveServices()
    {
        if (_animationService != null && _dragDropService != null) return;

        var window = Window.GetWindow(this);
        if (window?.DataContext is DockViewModel vm)
        {
            var services = (IServiceProvider)vm.GetType().GetProperty("Services")?.GetValue(vm)!;
            _animationService = services.GetService<WpfAnimationService>();
            _dragDropService = services.GetService<DragDropService>();
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        ResolveServices();
        if (e.NewValue is DockAppItem item)
        {
            _iconSize = item.IsPinned ? 48 : 44;
            _zoomFactor = 1.5;

            var config = GetConfig();
            if (config != null)
            {
                _iconSize = config.IconSize;
                _zoomFactor = config.ZoomFactor;
            }

            UpdateIconSize();
            UpdateRunningIndicator(config);
        }
    }

    private DockConfig? GetConfig()
    {
        var window = Window.GetWindow(this);
        if (window?.DataContext is not DockViewModel vm) return null;
        var services = (IServiceProvider)vm.GetType().GetProperty("Services")?.GetValue(vm)!;
        if (services.GetService(typeof(IConfigService)) is not IConfigService configService) return null;
        return configService.Current.Dock;
    }

    private void UpdateIconSize()
    {
        IconGrid.Width = _iconSize;
        IconGrid.Height = _iconSize;
        IconImage.Width = _iconSize;
        IconImage.Height = _iconSize;

        if (ScaleTransform != null)
        {
            ScaleTransform.CenterX = _iconSize / 2;
            ScaleTransform.CenterY = _iconSize / 2;
        }
    }

    private void UpdateRunningIndicator(TaskbarIsland.Config.ConfigModels.DockConfig? config)
    {
        if (config == null) return;

        var style = config.RunningIndicator;
        var showIndicator = config.ShowRunningIndicator;

        RunningIndicator.Visibility = showIndicator && (style == RunningIndicatorStyle.Dot || style == RunningIndicatorStyle.AccentColor)
            ? Visibility.Visible : Visibility.Collapsed;

        RunningBar.Visibility = showIndicator && style == RunningIndicatorStyle.Bar
            ? Visibility.Visible : Visibility.Collapsed;

        if (style == RunningIndicatorStyle.AccentColor)
        {
            RunningIndicator.Background = (Brush)FindResource("WidgetAccentBrush");
        }
    }

    private void UserControl_MouseEnter(object sender, MouseEventArgs e)
    {
        AnimateHover(true);
        ShowBackground(true);
    }

    private void UserControl_MouseLeave(object sender, MouseEventArgs e)
    {
        AnimateHover(false);
        ShowBackground(false);
    }

    private void AnimateHover(bool zoomIn)
    {
        var animation = new DoubleAnimation
        {
            To = zoomIn ? _zoomFactor : 1.0,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        ScaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        ScaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private void ShowBackground(bool show)
    {
        var animation = new DoubleAnimation
        {
            To = show ? 1.0 : 0.0,
            Duration = TimeSpan.FromMilliseconds(150),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        BackgroundBorder.BeginAnimation(OpacityProperty, animation);
    }

    private void UserControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _dragDropService?.HandleMouseLeftButtonDown(sender, e, (DockAppItem)DataContext);
        }
    }

    private void UserControl_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            LaunchApp();
        }
        _dragDropService?.HandleMouseLeftButtonUp(sender, e);
    }

    private void UserControl_MouseMove(object sender, MouseEventArgs e)
    {
        _dragDropService?.HandleMouseMove(sender, e, (DockAppItem)DataContext);
    }

    private void UserControl_DragOver(object sender, DragEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window?.DataContext is DockViewModel vm)
        {
            _dragDropService?.HandleDragOver(sender, e, vm.RunningApps);
        }
    }

    private void UserControl_Drop(object sender, DragEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window?.DataContext is DockViewModel vm)
        {
            _dragDropService?.HandleDrop(sender, e, vm.RunningApps);
        }
    }

    private void LaunchApp()
    {
        if (DataContext is not DockAppItem item) return;

        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = item.ExecutablePath,
                Arguments = item.Arguments ?? string.Empty,
                WorkingDirectory = item.WorkingDirectory ?? Path.GetDirectoryName(item.ExecutablePath) ?? string.Empty,
                UseShellExecute = true
            };

            System.Diagnostics.Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to launch app: {ex.Message}");
        }
    }
}

public sealed class HalfConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return value is double d ? d / 2 : 0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed class BoolToVisibilityConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return value is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed class BoolToVisibilityInverseConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return value is true ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}