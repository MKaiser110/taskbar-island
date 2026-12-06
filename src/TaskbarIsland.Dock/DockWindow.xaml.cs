using System.Windows;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Dock.Models;
using TaskbarIsland.Dock.Services;
using TaskbarIsland.Dock.ViewModels;

namespace TaskbarIsland.Dock;

public partial class DockWindow : Window
{
    private readonly ILogger<DockWindow> _logger;
    private readonly IConfigService _configService;
    private readonly DockViewModel _viewModel;
    private readonly AppBarWindowService _appBarService;
    private readonly RunningAppsService _runningAppsService;
    private readonly IconCacheService _iconCache;
    private readonly WpfAnimationService _animationService;
    private readonly DragDropService _dragDropService;

    public DockWindow(
        ILogger<DockWindow> logger,
        IConfigService configService,
        DockViewModel viewModel,
        AppBarWindowService appBarService,
        RunningAppsService runningAppsService,
        IconCacheService iconCache,
        WpfAnimationService animationService,
        DragDropService dragDropService)
    {
        _logger = logger;
        _configService = configService;
        _viewModel = viewModel;
        _appBarService = appBarService;
        _runningAppsService = runningAppsService;
        _iconCache = iconCache;
        _animationService = animationService;
        _dragDropService = dragDropService;

        InitializeComponent();
        DataContext = _viewModel;

        _appBarService.AttachWindow(this);
        _configService.ConfigChanged += OnConfigChanged;
        _runningAppsService.RunningAppsChanged += OnRunningAppsChanged;

        Loaded += DockWindow_Loaded;
        Closed += DockWindow_Closed;
    }

    private void DockWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyTheme();
        ApplyBlur();
        _runningAppsService.Start();
    }

    private void DockWindow_Closed(object? sender, EventArgs e)
    {
        _runningAppsService.Stop();
        _configService.ConfigChanged -= OnConfigChanged;
        _runningAppsService.RunningAppsChanged -= OnRunningAppsChanged;
        _appBarService.Dispose();
    }

    private void OnConfigChanged(AppConfig newConfig)
    {
        Dispatcher.InvokeAsync(() =>
        {
            ApplyTheme();
            ApplyBlur();
            UpdateCornerRadius(newConfig.Dock.CornerRadius);
            _viewModel.UpdateConfig(newConfig.Dock);
        });
    }

    private void OnRunningAppsChanged(IReadOnlyList<RunningAppInfo> apps)
    {
        Dispatcher.InvokeAsync(() =>
        {
            _viewModel.UpdateRunningApps(apps, _iconCache);
        });
    }

    private void ApplyTheme()
    {
        var theme = _configService.Current.Appearance.Theme;
        var opacity = _configService.Current.Appearance.GlobalOpacity;

        Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(
                (byte)(opacity * 255), 0x1A, 0x1A, 0x2E));

        Resources["WidgetHeaderBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(
                (byte)(opacity * 255), 0x14, 0x14, 0x24));

        Resources["WidgetOverlayBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(128, 0, 0, 0));

        Resources["WidgetBorderBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(51, 255, 255, 255));

        Resources["WidgetSelectionBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(51, 0, 120, 212));

        Resources["WidgetAccentBrush"] = GetAccentBrush();
        Resources["WidgetTextBrush"] = System.Windows.Media.Brushes.White;
        Resources["WidgetSubtextBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xB0, 0xB0, 0xB0));
        Resources["WidgetDisabledBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x60, 0x60, 0x60));
        Resources["WidgetOnAccentBrush"] = System.Windows.Media.Brushes.White;

        ApplyThemeSpecific(theme);
    }

    private void ApplyThemeSpecific(Theme theme)
    {
        switch (theme)
        {
            case Theme.White:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 0xFA, 0xFA, 0xFA));
                Resources["WidgetTextBrush"] = System.Windows.Media.Brushes.Black;
                Resources["WidgetSubtextBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x60, 0x60, 0x60));
                Resources["WidgetBorderBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(100, 0, 0, 0));
                break;

            case Theme.Black:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 0x10, 0x10, 0x10));
                Resources["WidgetTextBrush"] = System.Windows.Media.Brushes.White;
                Resources["WidgetSubtextBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xB0, 0xB0, 0xB0));
                Resources["WidgetBorderBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(100, 255, 255, 255));
                break;

            case Theme.Tahoe:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 0x00, 0x1A, 0x3A));
                Resources["WidgetAccentBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4));
                break;

            case Theme.Glass:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(100, 0x1A, 0x1A, 0x2E));
                break;

            case Theme.IOS:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 0x1A, 0x1A, 0x2E));
                Resources["WidgetAccentBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x7A, 0xFF));
                break;

            case Theme.Midnight:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 0x0A, 0x0A, 0x1A));
                Resources["WidgetAccentBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6C, 0x4C, 0xD4));
                break;

            case Theme.Clean:
                Resources["WidgetSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 0x20, 0x20, 0x30));
                Resources["WidgetBorderBrush"] = System.Windows.Media.Brushes.Transparent;
                break;
        }
    }

    private System.Windows.Media.Brush GetAccentBrush()
    {
        var accentConfig = _configService.Current.Appearance.AccentColor;
        if (!accentConfig.UseSystemAccent && !string.IsNullOrEmpty(accentConfig.CustomColor))
        {
            try
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(accentConfig.CustomColor);
                return new System.Windows.Media.SolidColorBrush(color);
            }
            catch
            {
            }
        }

        try
        {
            var accentValue = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", 0xFF0078D4);
            if (accentValue is int colorValue)
            {
                var accent = System.Windows.Media.Color.FromArgb(
                    (byte)(colorValue >> 24),
                    (byte)(colorValue >> 16),
                    (byte)(colorValue >> 8),
                    (byte)colorValue);
                return new System.Windows.Media.SolidColorBrush(accent);
            }
        }
        catch
        {
        }

        return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4));
    }

    private void ApplyBlur()
    {
        var config = _configService.Current.Dock;
        if (config.EnableBlur)
        {
            Views.BlurHelper.ApplyBlur(this, config.BlurType, config.BackgroundOpacity, _logger);
        }
        else
        {
            Views.BlurHelper.RemoveBlur(this, _logger);
        }
    }

    private void UpdateCornerRadius(CornerRadiusConfig config)
    {
        DockBorder.CornerRadius = new CornerRadius(
            config.TopLeft, config.TopRight, config.BottomRight, config.BottomLeft);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
    }

    private void Window_Closed(object sender, EventArgs e)
    {
    }
}