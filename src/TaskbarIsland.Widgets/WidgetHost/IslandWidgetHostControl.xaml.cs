using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TaskbarIsland.Widgets.WidgetHost;

public partial class IslandWidgetHostControl : UserControl
{
    public IslandWidgetHostControl()
    {
        InitializeComponent();
    }
}

public sealed class IslandTabItem
{
    public required string Header { get; init; }
    public required ICommand SelectCommand { get; init; }
    public required bool IsEnabled { get; init; }
    public required UIElement? Content { get; init; }
}