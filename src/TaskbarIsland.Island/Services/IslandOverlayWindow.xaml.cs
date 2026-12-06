using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Interop;
using TaskbarIsland.Island.Models;
using TaskbarIsland.Island.Widgets;

namespace TaskbarIsland.Island.Services;

public partial class IslandOverlayWindow : Window
{
    private readonly ILogger<IslandOverlayWindow> _logger;
    private readonly IslandConfig _config;
    private IntPtr _hwnd;
    private bool _disposed;

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(IslandOverlayWindow),
            new PropertyMetadata(new CornerRadius(18), OnCornerRadiusChanged));

    public static readonly DependencyProperty BackgroundOpacityProperty =
        DependencyProperty.Register(nameof(BackgroundOpacity), typeof(double), typeof(IslandOverlayWindow),
            new PropertyMetadata(0.7, OnBackgroundOpacityChanged));

    public static readonly DependencyProperty TabItemsProperty =
        DependencyProperty.Register(nameof(TabItems), typeof(System.Collections.Generic.IList<IslandTab>), typeof(IslandOverlayWindow),
            new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedTabIndexProperty =
        DependencyProperty.Register(nameof(SelectedTabIndex), typeof(int), typeof(IslandOverlayWindow),
            new PropertyMetadata(0, OnSelectedTabIndexChanged));

    public static readonly DependencyProperty SelectedTabContentProperty =
        DependencyProperty.Register(nameof(SelectedTabContent), typeof(UIElement), typeof(IslandOverlayWindow),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CompactViewDataProperty =
        DependencyProperty.Register(nameof(CompactViewData), typeof(CompactViewData), typeof(IslandOverlayWindow),
            new PropertyMetadata(null));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double BackgroundOpacity
    {
        get => (double)GetValue(BackgroundOpacityProperty);
        set => SetValue(BackgroundOpacityProperty, value);
    }

    public System.Collections.Generic.IList<IslandTab> TabItems
    {
        get => (System.Collections.Generic.IList<IslandTab>)GetValue(TabItemsProperty);
        set => SetValue(TabItemsProperty, value);
    }

    public int SelectedTabIndex
    {
        get => (int)GetValue(SelectedTabIndexProperty);
        set => SetValue(SelectedTabIndexProperty, value);
    }

    public UIElement? SelectedTabContent
    {
        get => (UIElement?)GetValue(SelectedTabContentProperty);
        set => SetValue(SelectedTabContentProperty, value);
    }

    public CompactViewData? CompactViewData
    {
        get => (CompactViewData?)GetValue(CompactViewDataProperty);
        set => SetValue(CompactViewDataProperty, value);
    }

    public IslandOverlayWindow(ILogger<IslandOverlayWindow> logger, IOptions<IslandConfig> config)
    {
        _logger = logger;
        _config = config.Value;
        InitializeComponent();
        Loaded += OnLoaded;
        Closed += OnClosed;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseRightButtonDown += OnMouseRightButtonDown;
        KeyDown += OnKeyDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _hwnd = new WindowInteropHelper(this).EnsureHandle();
            ApplyWindowStyles();
            ApplyBlur();
            PositionWindow();
            UpdateClickThrough(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize IslandOverlayWindow");
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Dispose();
    }

    private void ApplyWindowStyles()
    {
        var exStyle = Win32.GetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE);
        var newExStyle = exStyle | Win32.WS_EX_LAYERED | Win32.WS_EX_TOPMOST | Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW;
        Win32.SetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE, newExStyle);

        Win32.SetWindowPos(_hwnd, new IntPtr(Win32.HWND_TOPMOST), 0, 0, 0, 0,
            Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | Win32.SWP_FRAMECHANGED);
    }

    private void ApplyBlur()
    {
        try
        {
            int backdropType = _config.BlurType switch
            {
                BlurType.Mica => Win32.DWMSBT_MAINWINDOW,
                BlurType.Acrylic => Win32.DWMSBT_TRANSIENTWINDOW,
                _ => Win32.DWMSBT_MAINWINDOW
            };

            Win32.DwmSetWindowAttribute(_hwnd, Win32.DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));

            var margins = new Win32.MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
            Win32.DwmExtendFrameIntoClientArea(_hwnd, ref margins);

            Background = Brushes.Transparent;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply blur, using fallback");
        }
    }

    private void PositionWindow()
    {
        var workArea = SystemParameters.WorkArea;
        var width = _config.ExpandedWidth;
        var height = _config.CompactHeight;
        var left = (workArea.Width - width) / 2 + workArea.Left;
        var top = workArea.Top;

        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    public void UpdateClickThrough(bool enable)
    {
        if (_disposed || _hwnd == IntPtr.Zero) return;

        try
        {
            var exStyle = Win32.GetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE);
            IntPtr newExStyle;

            if (enable)
            {
                newExStyle = exStyle | Win32.WS_EX_TRANSPARENT;
            }
            else
            {
                newExStyle = exStyle & ~Win32.WS_EX_TRANSPARENT;
            }

            if (exStyle != newExStyle)
            {
                Win32.SetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE, newExStyle);
                Win32.SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | Win32.SWP_FRAMECHANGED);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update click-through");
        }
    }

    public void SetState(IslandState state)
    {
        SetVisualState(state);
        ApplyStateSize(state);
        PositionWindow();
    }

    public void SetVisualState(IslandState state)
    {
        switch (state)
        {
            case IslandState.Compact:
                TabBarControl.Visibility = Visibility.Collapsed;
                TabContentHost.Visibility = Visibility.Collapsed;
                CompactViewControl.Visibility = Visibility.Visible;
                UpdateClickThrough(_config.ClickThroughInCompact);
                break;

            case IslandState.Expanded:
                TabBarControl.Visibility = Visibility.Visible;
                TabContentHost.Visibility = Visibility.Visible;
                CompactViewControl.Visibility = Visibility.Collapsed;
                UpdateClickThrough(false);
                break;

            case IslandState.Hidden:
                Visibility = Visibility.Collapsed;
                break;
        }
    }

    public void ApplyStateSize(IslandState state)
    {
        switch (state)
        {
            case IslandState.Compact:
                Width = _config.ExpandedWidth;
                Height = _config.CompactHeight;
                CornerRadius = new CornerRadius(_config.CompactHeight / 2.0);
                break;

            case IslandState.Expanded:
                Width = _config.ExpandedWidth;
                Height = _config.ExpandedHeight;
                CornerRadius = new CornerRadius(16);
                break;

            case IslandState.Hidden:
                break;
        }
    }

    public void SetInitialSize(IslandState fromState, IslandState toState)
    {
        switch (toState)
        {
            case IslandState.Compact when fromState == IslandState.Hidden:
                Width = _config.ExpandedWidth;
                Height = 0;
                CornerRadius = new CornerRadius(_config.CompactHeight / 2.0);
                Opacity = 0;
                break;

            case IslandState.Expanded when fromState == IslandState.Compact:
                Width = _config.ExpandedWidth;
                Height = _config.CompactHeight;
                CornerRadius = new CornerRadius(_config.CompactHeight / 2.0);
                break;

            case IslandState.Compact when fromState == IslandState.Expanded:
                Width = _config.ExpandedWidth;
                Height = _config.ExpandedHeight;
                CornerRadius = new CornerRadius(16);
                break;

            case IslandState.Hidden when fromState == IslandState.Compact:
                Width = _config.ExpandedWidth;
                Height = _config.CompactHeight;
                CornerRadius = new CornerRadius(_config.CompactHeight / 2.0);
                Opacity = 1;
                break;
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) return;
        DragMove();
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
        }
    }

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IslandOverlayWindow window && e.NewValue is CornerRadius radius)
        {
            window.BackgroundBorder.CornerRadius = radius;
        }
    }

    private static void OnBackgroundOpacityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IslandOverlayWindow window)
        {
            window.BackgroundBorder.Opacity = (double)e.NewValue;
        }
    }

    private static void OnSelectedTabIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IslandOverlayWindow window && window.TabItems != null)
        {
            var index = (int)e.NewValue;
            if (index >= 0 && index < window.TabItems.Count)
            {
                window.SelectedTabContent = window.TabItems[index].Content;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Loaded -= OnLoaded;
        Closed -= OnClosed;
        MouseLeftButtonDown -= OnMouseLeftButtonDown;
        MouseRightButtonDown -= OnMouseRightButtonDown;
        KeyDown -= OnKeyDown;

        try
        {
            if (_hwnd != IntPtr.Zero)
            {
                Win32.SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    Win32.SWP_HIDEWINDOW | Win32.SWP_NOACTIVATE);
            }
        }
        catch { }
    }
}