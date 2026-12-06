using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

using TaskbarIsland.Island.Models;

namespace TaskbarIsland.Island.Widgets;

public partial class IslandCompactViewControl : UserControl
{
    public IslandCompactViewControl()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is CompactViewData data)
        {
            Visibility = Visibility.Visible;
        }
        else
        {
            Visibility = Visibility.Collapsed;
        }
    }

    private void OnPlayPauseClick(object sender, RoutedEventArgs e)
    {
        // Event wird über IslandService gehandhabt
    }
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value != null ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class PlayPauseIconConverter : IValueConverter
{
    public static readonly Geometry PlayGeometry = Geometry.Parse("M8 5v14l11-7z");
    public static readonly Geometry PauseGeometry = Geometry.Parse("M6 4h4v16H6V4zm8 0h4v16h-4V4z");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? PauseGeometry : PlayGeometry;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}