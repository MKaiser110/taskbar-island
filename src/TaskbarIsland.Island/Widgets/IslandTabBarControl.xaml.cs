using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using TaskbarIsland.Island.Models;

namespace TaskbarIsland.Island.Widgets;

public partial class IslandTabBarControl : UserControl
{
    public static readonly DependencyProperty TabItemsProperty =
        DependencyProperty.Register(nameof(TabItems), typeof(IList<IslandTab>), typeof(IslandTabBarControl),
            new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedTabIndexProperty =
        DependencyProperty.Register(nameof(SelectedTabIndex), typeof(int), typeof(IslandTabBarControl),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedTabIndexChanged));

    public IList<IslandTab>? TabItems
    {
        get => (IList<IslandTab>?)GetValue(TabItemsProperty);
        set => SetValue(TabItemsProperty, value);
    }

    public int SelectedTabIndex
    {
        get => (int)GetValue(SelectedTabIndexProperty);
        set => SetValue(SelectedTabIndexProperty, value);
    }

    public IslandTabBarControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        PreviewMouseWheel += OnMouseWheel;
        KeyDown += OnKeyDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Focusable = true;
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (TabItems == null || TabItems.Count <= 1) return;

        var delta = e.Delta > 0 ? -1 : 1;
        var newIndex = (SelectedTabIndex + delta + TabItems.Count) % TabItems.Count;
        SelectedTabIndex = newIndex;
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (TabItems == null || TabItems.Count <= 1) return;

        switch (e.Key)
        {
            case Key.Left:
                SelectedTabIndex = (SelectedTabIndex - 1 + TabItems.Count) % TabItems.Count;
                e.Handled = true;
                break;
            case Key.Right:
                SelectedTabIndex = (SelectedTabIndex + 1) % TabItems.Count;
                e.Handled = true;
                break;
        }
    }

    private static void OnSelectedTabIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IslandTabBarControl control)
        {
            control.TabIndicatorsPanel.SelectedIndex = (int)e.NewValue;
        }
    }
}