using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Microsoft.Extensions.DependencyInjection;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Models;
using TaskbarIsland.Dock.ViewModels;

namespace TaskbarIsland.Dock.Views;

public partial class ConfigWindow : Window
{
    private readonly IConfigService _configService;
    private readonly IServiceProvider _services;
    private AppConfig _workingConfig;

    public ConfigWindow(IConfigService configService, IServiceProvider services)
    {
        _configService = configService;
        _services = services;
        _workingConfig = CloneConfig(configService.Current);

        InitializeComponent();
        LoadTabContent("General");
    }

    private void OnTabChanged(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.IsChecked == true)
        {
            LoadTabContent(rb.Content.ToString()!);
        }
    }

    private void LoadTabContent(string tabName)
    {
        TabContent.Content = tabName switch
        {
            "General" => CreateGeneralTab(),
            "Dock" => CreateDockTab(),
            "Island" => CreateIslandTab(),
            "Widgets" => CreateWidgetsTab(),
            "Hotkeys" => CreateHotkeysTab(),
            "Appearance" => CreateAppearanceTab(),
            "CalDAV" => CreateCalDavTab(),
            "About" => CreateAboutTab(),
            _ => new TextBlock { Text = "Tab not implemented" }
        };
    }

    private UIElement CreateGeneralTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "General Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(CreateCheckBox("Start with Windows", "StartWithWindows", _workingConfig.General.StartWithWindows,
            v => _workingConfig = _workingConfig with { General = _workingConfig.General with { StartWithWindows = v } }));
        panel.Children.Add(CreateCheckBox("Start Minimized", "StartMinimized", _workingConfig.General.StartMinimized,
            v => _workingConfig = _workingConfig with { General = _workingConfig.General with { StartMinimized = v } }));
        panel.Children.Add(CreateCheckBox("Check for Updates", "CheckForUpdates", _workingConfig.General.CheckForUpdates,
            v => _workingConfig = _workingConfig with { General = _workingConfig.General with { CheckForUpdates = v } }));

        panel.Children.Add(new Label { Content = "Language" });
        var langCombo = new ComboBox
        {
            ItemsSource = new[] { "de-DE", "en-US", "fr-FR", "es-ES" },
            SelectedItem = _workingConfig.General.Language
        };
        langCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { General = _workingConfig.General with { Language = (string)langCombo.SelectedItem! } };
        panel.Children.Add(langCombo);

        panel.Children.Add(new Label { Content = "Log Level" });
        var logCombo = new ComboBox
        {
            ItemsSource = Enum.GetValues(typeof(LogLevel)),
            SelectedItem = _workingConfig.General.LogLevel
        };
        logCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { General = _workingConfig.General with { LogLevel = (LogLevel)logCombo.SelectedItem! } };
        panel.Children.Add(logCombo);

        return panel;
    }

    private UIElement CreateDockTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "Dock Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(new Label { Content = "Position" });
        var posCombo = new ComboBox
        {
            ItemsSource = Enum.GetValues(typeof(AppBarEdge)),
            SelectedItem = _workingConfig.Dock.Position
        };
        posCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { Position = (AppBarEdge)posCombo.SelectedItem! } };
        panel.Children.Add(posCombo);

        panel.Children.Add(new Label { Content = "Icon Size" });
        var iconSizeSlider = new Slider { Minimum = 32, Maximum = 128, Value = _workingConfig.Dock.IconSize, IsSnapToTickEnabled = true, TickFrequency = 4 };
        var iconSizeLabel = new TextBlock { Text = $"Current: {_workingConfig.Dock.IconSize}px", Foreground = (Brush)FindResource("WidgetSubtextBrush") };
        iconSizeSlider.ValueChanged += (s, e) =>
        {
            var val = (int)e.NewValue;
            iconSizeLabel.Text = $"Current: {val}px";
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { IconSize = val } };
        };
        panel.Children.Add(iconSizeSlider);
        panel.Children.Add(iconSizeLabel);

        panel.Children.Add(new Label { Content = "Zoom Factor" });
        var zoomSlider = new Slider { Minimum = 1.0, Maximum = 3.0, Value = _workingConfig.Dock.ZoomFactor, TickFrequency = 0.1 };
        var zoomLabel = new TextBlock { Text = $"Current: {_workingConfig.Dock.ZoomFactor:F1}x", Foreground = (Brush)FindResource("WidgetSubtextBrush") };
        zoomSlider.ValueChanged += (s, e) =>
        {
            zoomLabel.Text = $"Current: {e.NewValue:F1}x";
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { ZoomFactor = e.NewValue } };
        };
        panel.Children.Add(zoomSlider);
        panel.Children.Add(zoomLabel);

        panel.Children.Add(new Label { Content = "Running Indicator Style" });
        var indicatorCombo = new ComboBox
        {
            ItemsSource = Enum.GetValues(typeof(RunningIndicatorStyle)),
            SelectedItem = _workingConfig.Dock.RunningIndicator
        };
        indicatorCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { RunningIndicator = (RunningIndicatorStyle)indicatorCombo.SelectedItem! } };
        panel.Children.Add(indicatorCombo);

        panel.Children.Add(CreateCheckBox("Show Running Indicator", "ShowRunningIndicator", _workingConfig.Dock.ShowRunningIndicator,
            v => _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { ShowRunningIndicator = v } }));
        panel.Children.Add(CreateCheckBox("Enable Blur", "EnableBlur", _workingConfig.Dock.EnableBlur,
            v => _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { EnableBlur = v } }));

        panel.Children.Add(new Label { Content = "Blur Type" });
        var blurCombo = new ComboBox
        {
            ItemsSource = Enum.GetValues(typeof(BlurType)),
            SelectedItem = _workingConfig.Dock.BlurType
        };
        blurCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { BlurType = (BlurType)blurCombo.SelectedItem! } };
        panel.Children.Add(blurCombo);

        panel.Children.Add(new Label { Content = "Background Opacity" });
        var opacitySlider = new Slider { Minimum = 0.0, Maximum = 1.0, Value = _workingConfig.Dock.BackgroundOpacity, TickFrequency = 0.1 };
        var opacityLabel = new TextBlock { Text = $"Current: {_workingConfig.Dock.BackgroundOpacity:P0}", Foreground = (Brush)FindResource("WidgetSubtextBrush") };
        opacitySlider.ValueChanged += (s, e) =>
        {
            opacityLabel.Text = $"Current: {e.NewValue:P0}";
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { BackgroundOpacity = e.NewValue } };
        };
        panel.Children.Add(opacitySlider);
        panel.Children.Add(opacityLabel);

        panel.Children.Add(new Label { Content = "Monitor" });
        var monitorCombo = new ComboBox
        {
            ItemsSource = new[] { "Primary (0)", "Secondary (1)", "Third (2)" },
            SelectedIndex = _workingConfig.Dock.MonitorIndex
        };
        monitorCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { Dock = _workingConfig.Dock with { MonitorIndex = monitorCombo.SelectedIndex } };
        panel.Children.Add(monitorCombo);

        return panel;
    }

    private UIElement CreateIslandTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "Dynamic Island Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(CreateCheckBox("Enabled", "IslandEnabled", _workingConfig.Island.Enabled,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { Enabled = v } }));

        panel.Children.Add(new Label { Content = "Compact Height" });
        var compactSlider = new Slider { Minimum = 20, Maximum = 100, Value = _workingConfig.Island.CompactHeight };
        compactSlider.ValueChanged += (s, e) =>
            _workingConfig = _workingConfig with { Island = _workingConfig.Island with { CompactHeight = (int)e.NewValue } };
        panel.Children.Add(compactSlider);

        panel.Children.Add(new Label { Content = "Expanded Width" });
        var expandWSlider = new Slider { Minimum = 200, Maximum = 800, Value = _workingConfig.Island.ExpandedWidth };
        expandWSlider.ValueChanged += (s, e) =>
            _workingConfig = _workingConfig with { Island = _workingConfig.Island with { ExpandedWidth = (int)e.NewValue } };
        panel.Children.Add(expandWSlider);

        panel.Children.Add(new Label { Content = "Expanded Height" });
        var expandHSlider = new Slider { Minimum = 80, Maximum = 300, Value = _workingConfig.Island.ExpandedHeight };
        expandHSlider.ValueChanged += (s, e) =>
            _workingConfig = _workingConfig with { Island = _workingConfig.Island with { ExpandedHeight = (int)e.NewValue } };
        panel.Children.Add(expandHSlider);

        panel.Children.Add(CreateCheckBox("Expand on Hover", "ExpandOnHover", _workingConfig.Island.ExpandOnHover,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { ExpandOnHover = v } }));
        panel.Children.Add(CreateCheckBox("Expand on Click", "ExpandOnClick", _workingConfig.Island.ExpandOnClick,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { ExpandOnClick = v } }));
        panel.Children.Add(CreateCheckBox("Click-through in Compact", "ClickThroughCompact", _workingConfig.Island.ClickThroughInCompact,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { ClickThroughInCompact = v } }));
        panel.Children.Add(CreateCheckBox("Close on Click Outside", "CloseOnClickOutside", _workingConfig.Island.CloseOnClickOutside,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { CloseOnClickOutside = v } }));

        panel.Children.Add(new Label { Content = "Game Mode Enabled" });
        var gameModeCheck = CreateCheckBox("Enabled", "GameModeEnabled", _workingConfig.Island.GameMode.Enabled,
            v => _workingConfig = _workingConfig with { Island = _workingConfig.Island with { GameMode = _workingConfig.Island.GameMode with { Enabled = v } } });
        panel.Children.Add(gameModeCheck);

        return panel;
    }

    private UIElement CreateWidgetsTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "Widget Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        var widgets = new (string, object)[]
        {
            ("Clock", _workingConfig.Widgets.Clock),
            ("Calendar", _workingConfig.Widgets.Calendar),
            ("Media", _workingConfig.Widgets.Media),
            ("Bluetooth", _workingConfig.Widgets.Bluetooth),
            ("Timer", _workingConfig.Widgets.Timer),
            ("Screenshot", _workingConfig.Widgets.Screenshot)
        };

        foreach (var widget in widgets)
        {
            var name = widget.Item1;
            var config = widget.Item2;
            var group = new GroupBox
            {
                Header = name,
                Margin = new Thickness(0, 8, 0, 0),
                Foreground = (Brush)FindResource("WidgetTextBrush"),
                BorderBrush = (Brush)FindResource("WidgetBorderBrush")
            };

            var inner = new StackPanel { Margin = new Thickness(8) };
            inner.Children.Add(CreateCheckBox("Enabled", $"{name}Enabled", GetWidgetEnabled(config),
                v => UpdateWidgetCommonProperty(name, c => SetWidgetEnabled(c, v))));
            inner.Children.Add(CreateCheckBox("Show in Dock", $"{name}ShowInDock", GetWidgetShowInDock(config),
                v => UpdateWidgetCommonProperty(name, c => SetWidgetShowInDock(c, v))));
            inner.Children.Add(CreateCheckBox("Show in Island", $"{name}ShowInIsland", GetWidgetShowInIsland(config),
                v => UpdateWidgetCommonProperty(name, c => SetWidgetShowInIsland(c, v))));

            if (name == "Clock")
            {
                inner.Children.Add(CreateCheckBox("Show Seconds", "ShowSeconds", ((ClockWidgetConfig)config).ShowSeconds,
                    v => UpdateWidgetConfig(name, c => c with { ShowSeconds = v })));
                inner.Children.Add(CreateCheckBox("24 Hour Format", "Use24Hour", ((ClockWidgetConfig)config).Use24HourFormat,
                    v => UpdateWidgetConfig(name, c => c with { Use24HourFormat = v })));
            }
            else if (name == "Calendar")
            {
                inner.Children.Add(new Label { Content = "Sync Interval (minutes)" });
                var syncSlider = new Slider { Minimum = 1, Maximum = 1440, Value = ((CalendarWidgetConfig)config).SyncIntervalMinutes };
                syncSlider.ValueChanged += (s, e) =>
                    UpdateWidgetConfig(name, c => c with { SyncIntervalMinutes = (int)e.NewValue });
                inner.Children.Add(syncSlider);
            }

            group.Content = inner;
            panel.Children.Add(group);
        }

        return panel;
    }

    private void UpdateWidgetConfig(string name, Func<ClockWidgetConfig, ClockWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Clock = updater(widgets.Clock) } };
    }

    private void UpdateWidgetConfig(string name, Func<CalendarWidgetConfig, CalendarWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Calendar = updater(widgets.Calendar) } };
    }

    private void UpdateWidgetConfig(string name, Func<MediaWidgetConfig, MediaWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Media = updater(widgets.Media) } };
    }

    private void UpdateWidgetConfig(string name, Func<BluetoothWidgetConfig, BluetoothWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Bluetooth = updater(widgets.Bluetooth) } };
    }

    private void UpdateWidgetConfig(string name, Func<TimerWidgetConfig, TimerWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Timer = updater(widgets.Timer) } };
    }

    private void UpdateWidgetConfig(string name, Func<ScreenshotWidgetConfig, ScreenshotWidgetConfig> updater)
    {
        var widgets = _workingConfig.Widgets;
        _workingConfig = _workingConfig with { Widgets = widgets with { Screenshot = updater(widgets.Screenshot) } };
    }

    private void UpdateWidgetCommonProperty(string name, Action<object> updater)
    {
        var widgets = _workingConfig.Widgets;
        object? config = name switch
        {
            "Clock" => widgets.Clock,
            "Calendar" => widgets.Calendar,
            "Media" => widgets.Media,
            "Bluetooth" => widgets.Bluetooth,
            "Timer" => widgets.Timer,
            "Screenshot" => widgets.Screenshot,
            _ => null
        };

        if (config != null)
        {
            updater(config);
            var newWidgets = name switch
            {
                "Clock" => widgets with { Clock = (ClockWidgetConfig)config },
                "Calendar" => widgets with { Calendar = (CalendarWidgetConfig)config },
                "Media" => widgets with { Media = (MediaWidgetConfig)config },
                "Bluetooth" => widgets with { Bluetooth = (BluetoothWidgetConfig)config },
                "Timer" => widgets with { Timer = (TimerWidgetConfig)config },
                "Screenshot" => widgets with { Screenshot = (ScreenshotWidgetConfig)config },
                _ => widgets
            };
            _workingConfig = _workingConfig with { Widgets = newWidgets };
        }
    }

    private static bool GetWidgetEnabled(object config)
    {
        var prop = config.GetType().GetProperty("Enabled");
        return prop?.GetValue(config) as bool? ?? false;
    }

    private static void SetWidgetEnabled(object config, bool value)
    {
        var prop = config.GetType().GetProperty("Enabled");
        prop?.SetValue(config, value);
    }

    private static bool GetWidgetShowInDock(object config)
    {
        var prop = config.GetType().GetProperty("ShowInDock");
        return prop?.GetValue(config) as bool? ?? false;
    }

    private static void SetWidgetShowInDock(object config, bool value)
    {
        var prop = config.GetType().GetProperty("ShowInDock");
        prop?.SetValue(config, value);
    }

    private static bool GetWidgetShowInIsland(object config)
    {
        var prop = config.GetType().GetProperty("ShowInIsland");
        return prop?.GetValue(config) as bool? ?? false;
    }

    private static void SetWidgetShowInIsland(object config, bool value)
    {
        var prop = config.GetType().GetProperty("ShowInIsland");
        prop?.SetValue(config, value);
    }

    private UIElement CreateHotkeysTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "Hotkey Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        var hotkeys = new[]
        {
            ("Toggle Island", _workingConfig.Hotkeys.ToggleIsland),
            ("Toggle Dock", _workingConfig.Hotkeys.ToggleDock),
            ("Open Config", _workingConfig.Hotkeys.OpenConfig),
            ("Command Bar", _workingConfig.Hotkeys.CommandBar),
            ("Screenshot Area", _workingConfig.Hotkeys.ScreenshotArea),
            ("Screenshot Window", _workingConfig.Hotkeys.ScreenshotWindow),
            ("Screenshot Fullscreen", _workingConfig.Hotkeys.ScreenshotFullscreen)
        };

        foreach (var (name, hotkey) in hotkeys)
        {
            var grid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var txtBox = new TextBox { Text = hotkey.Keys, Margin = new Thickness(0, 0, 8, 0) };
            txtBox.TextChanged += (s, e) =>
            {
                UpdateHotkey(name, txtBox.Text);
            };
            Grid.SetColumn(txtBox, 0);
            grid.Children.Add(txtBox);

            var chkBox = new CheckBox { Content = "Enabled", IsChecked = hotkey.Enabled, VerticalAlignment = VerticalAlignment.Center };
            chkBox.Checked += (s, e) => UpdateHotkey(name, txtBox.Text, true);
            chkBox.Unchecked += (s, e) => UpdateHotkey(name, txtBox.Text, false);
            Grid.SetColumn(chkBox, 1);
            grid.Children.Add(chkBox);

            panel.Children.Add(new Label { Content = name });
            panel.Children.Add(grid);
        }

        return panel;
    }

    private void UpdateHotkey(string name, string keys, bool? enabled = null)
    {
        var hotkeys = _workingConfig.Hotkeys;
        var newHotkeys = hotkeys with { };

        switch (name)
        {
            case "Toggle Island": newHotkeys = hotkeys with { ToggleIsland = hotkeys.ToggleIsland with { Keys = keys, Enabled = enabled ?? hotkeys.ToggleIsland.Enabled } }; break;
            case "Toggle Dock": newHotkeys = hotkeys with { ToggleDock = hotkeys.ToggleDock with { Keys = keys, Enabled = enabled ?? hotkeys.ToggleDock.Enabled } }; break;
            case "Open Config": newHotkeys = hotkeys with { OpenConfig = hotkeys.OpenConfig with { Keys = keys, Enabled = enabled ?? hotkeys.OpenConfig.Enabled } }; break;
            case "Command Bar": newHotkeys = hotkeys with { CommandBar = hotkeys.CommandBar with { Keys = keys, Enabled = enabled ?? hotkeys.CommandBar.Enabled } }; break;
            case "Screenshot Area": newHotkeys = hotkeys with { ScreenshotArea = hotkeys.ScreenshotArea with { Keys = keys, Enabled = enabled ?? hotkeys.ScreenshotArea.Enabled } }; break;
            case "Screenshot Window": newHotkeys = hotkeys with { ScreenshotWindow = hotkeys.ScreenshotWindow with { Keys = keys, Enabled = enabled ?? hotkeys.ScreenshotWindow.Enabled } }; break;
            case "Screenshot Fullscreen": newHotkeys = hotkeys with { ScreenshotFullscreen = hotkeys.ScreenshotFullscreen with { Keys = keys, Enabled = enabled ?? hotkeys.ScreenshotFullscreen.Enabled } }; break;
        }

        _workingConfig = _workingConfig with { Hotkeys = newHotkeys };
    }

    private UIElement CreateAppearanceTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "Appearance Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(new Label { Content = "Theme" });
        var themeCombo = new ComboBox
        {
            ItemsSource = Enum.GetValues(typeof(Theme)),
            SelectedItem = _workingConfig.Appearance.Theme
        };
        themeCombo.SelectionChanged += (s, e) =>
            _workingConfig = _workingConfig with { Appearance = _workingConfig.Appearance with { Theme = (Theme)themeCombo.SelectedItem! } };
        panel.Children.Add(themeCombo);

        panel.Children.Add(CreateCheckBox("Follow System Theme", "FollowSystemTheme", _workingConfig.Appearance.FollowSystemTheme,
            v => _workingConfig = _workingConfig with { Appearance = _workingConfig.Appearance with { FollowSystemTheme = v } }));

        panel.Children.Add(new Label { Content = "Global Opacity" });
        var opacitySlider = new Slider { Minimum = 0.0, Maximum = 1.0, Value = _workingConfig.Appearance.GlobalOpacity, TickFrequency = 0.1 };
        var opacityLabel = new TextBlock { Text = $"Current: {_workingConfig.Appearance.GlobalOpacity:P0}", Foreground = (Brush)FindResource("WidgetSubtextBrush") };
        opacitySlider.ValueChanged += (s, e) =>
        {
            opacityLabel.Text = $"Current: {e.NewValue:P0}";
            _workingConfig = _workingConfig with { Appearance = _workingConfig.Appearance with { GlobalOpacity = e.NewValue } };
        };
        panel.Children.Add(opacitySlider);
        panel.Children.Add(opacityLabel);

        panel.Children.Add(new Label { Content = "Accent Color" });
        var accentCheck = CreateCheckBox("Use System Accent", "UseSystemAccent", _workingConfig.Appearance.AccentColor.UseSystemAccent,
            v => _workingConfig = _workingConfig with { Appearance = _workingConfig.Appearance with { AccentColor = _workingConfig.Appearance.AccentColor with { UseSystemAccent = v } } });
        panel.Children.Add(accentCheck);

        var customColorBox = new TextBox { Text = _workingConfig.Appearance.AccentColor.CustomColor ?? "#0078D4", Margin = new Thickness(0, 4, 0, 0) };
        customColorBox.TextChanged += (s, e) =>
            _workingConfig = _workingConfig with { Appearance = _workingConfig.Appearance with { AccentColor = _workingConfig.Appearance.AccentColor with { CustomColor = customColorBox.Text } } };
        panel.Children.Add(new Label { Content = "Custom Accent Color (HEX)" });
        panel.Children.Add(customColorBox);

        return panel;
    }

    private UIElement CreateCalDavTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "CalDAV Settings",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(CreateCheckBox("Enable CalDAV", "CalDavEnabled", _workingConfig.CalDav.Enabled,
            v => _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { Enabled = v } }));

        panel.Children.Add(new Label { Content = "Sync Interval (minutes)" });
        var syncSlider = new Slider { Minimum = 1, Maximum = 1440, Value = _workingConfig.CalDav.SyncIntervalMinutes };
        syncSlider.ValueChanged += (s, e) =>
            _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { SyncIntervalMinutes = (int)e.NewValue } };
        panel.Children.Add(syncSlider);

        panel.Children.Add(CreateCheckBox("Sync on Startup", "SyncOnStartup", _workingConfig.CalDav.SyncOnStartup,
            v => _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { SyncOnStartup = v } }));

        panel.Children.Add(CreateCheckBox("Show Sync Errors", "ShowSyncErrors", _workingConfig.CalDav.ShowSyncErrors,
            v => _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { ShowSyncErrors = v } }));

        panel.Children.Add(new TextBlock
        {
            Text = "Accounts (Passwords stored in Windows Credential Manager)",
            FontSize = 12,
            Foreground = (Brush)FindResource("WidgetSubtextBrush"),
            Margin = new Thickness(0, 16, 0, 8)
        });

        var accountsPanel = new StackPanel();
        foreach (var account in _workingConfig.CalDav.Accounts)
        {
            var group = new GroupBox
            {
                Header = account.DisplayName,
                Margin = new Thickness(0, 4, 0, 0),
                Foreground = (Brush)FindResource("WidgetTextBrush"),
                BorderBrush = (Brush)FindResource("WidgetBorderBrush")
            };

            var inner = new StackPanel { Margin = new Thickness(8) };
            inner.Children.Add(new Label { Content = "URL" });
            var urlBox = new TextBox { Text = account.Url };
            urlBox.TextChanged += (s, e) => UpdateAccount(account.Id, a => a with { Url = urlBox.Text });
            inner.Children.Add(urlBox);

            inner.Children.Add(new Label { Content = "Username" });
            var userBox = new TextBox { Text = account.Username };
            userBox.TextChanged += (s, e) => UpdateAccount(account.Id, a => a with { Username = userBox.Text });
            inner.Children.Add(userBox);

            inner.Children.Add(new Label { Content = "Password (stored securely)" });
            var passBox = new PasswordBox();
            passBox.PasswordChanged += (s, e) =>
            {
                if (_services.GetService(typeof(TaskbarIsland.Calendar.Services.ICredentialManagerService)) is TaskbarIsland.Calendar.Services.ICredentialManagerService credMgr)
                {
                    credMgr.SetPassword(account.Id, account.Username, passBox.Password);
                }
            };
            inner.Children.Add(passBox);

            inner.Children.Add(CreateCheckBox("Enabled", "Enabled", account.IsEnabled,
                v => UpdateAccount(account.Id, a => a with { IsEnabled = v })));

            group.Content = inner;
            accountsPanel.Children.Add(group);
        }

        panel.Children.Add(accountsPanel);

        var addBtn = new Button { Content = "Add Account", Style = (Style)FindResource("PrimaryButtonStyle"), Margin = new Thickness(0, 8, 0, 0) };
        addBtn.Click += (s, e) =>
        {
            var newAccount = new CalDavAccountConfig
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "New Account",
                Url = "",
                Username = ""
            };
            var newAccounts = _workingConfig.CalDav.Accounts.Append(newAccount).ToList();
            _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { Accounts = newAccounts } };
            LoadTabContent("CalDAV");
        };
        panel.Children.Add(addBtn);

        return panel;
    }

    private void UpdateAccount(string id, Func<CalDavAccountConfig, CalDavAccountConfig> updater)
    {
        var accounts = _workingConfig.CalDav.Accounts.Select(a => a.Id == id ? updater(a) : a).ToList();
        _workingConfig = _workingConfig with { CalDav = _workingConfig.CalDav with { Accounts = accounts } };
    }

    private UIElement CreateAboutTab()
    {
        var panel = new StackPanel { Margin = new Thickness(8) };

        panel.Children.Add(new TextBlock
        {
            Text = "About TaskbarIsland",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            Margin = new Thickness(0, 0, 0, 16)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "TaskbarIsland v1.0.0\n\nA Windows 11 Dock & Dynamic Island replacement\ninspired by macOS design.\n\nInspired by Fuwni/Atoll (github.com/Fuwni/dynamic-island-windows)\nfor architectural concepts and design reference.\n\nBuilt with .NET 8, WPF, and WinUI Composition API.",
            FontSize = 13,
            Foreground = (Brush)FindResource("WidgetTextBrush"),
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 22
        });

        panel.Children.Add(new TextBlock
        {
            Text = "\nLicenses:\nMIT License\n\nThird-party libraries:\n- Microsoft.Extensions.* (MIT)\n- Serilog (Apache-2.0)\n- CommunityToolkit (MIT)\n- CredentialManagement (MIT)\n- CalDav.NET (MIT)\n- Velopack (MIT)",
            FontSize = 11,
            Foreground = (Brush)FindResource("WidgetSubtextBrush"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 16, 0, 0)
        });

        return panel;
    }

    private CheckBox CreateCheckBox(string content, string name, bool isChecked, Action<bool> onChanged)
    {
        var checkBox = new CheckBox
        {
            Content = content,
            IsChecked = isChecked,
            Margin = new Thickness(0, 4, 0, 0)
        };
        checkBox.Checked += (s, e) => onChanged(true);
        checkBox.Unchecked += (s, e) => onChanged(false);
        return checkBox;
    }

    private static AppConfig CloneConfig(AppConfig source)
    {
        return source with
        {
            General = source.General with { },
            Dock = source.Dock with { },
            Island = source.Island with { },
            Widgets = source.Widgets with { },
            Hotkeys = source.Hotkeys with { },
            Appearance = source.Appearance with { },
            CalDav = source.CalDav with { }
        };
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        var configToApply = _workingConfig;
        var configService = _configService;
        configService.UpdateConfig(CreateUpdateAction(configToApply));
        _ = configService.SaveAsync();
    }

    private static Action<AppConfig> CreateUpdateAction(AppConfig config)
    {
        var holder = new ConfigHolder { Config = config };
        return holder.Update;
    }

    private sealed class ConfigHolder
    {
        public AppConfig Config { get; set; } = null!;
        public void Update(AppConfig _) => Config = Config;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Apply_Click(sender, e);
        Close();
    }
}