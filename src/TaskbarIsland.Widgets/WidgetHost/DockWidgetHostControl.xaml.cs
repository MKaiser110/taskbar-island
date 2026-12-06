using System.Windows;
using System.Windows.Controls;

using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.WidgetHost;

public partial class DockWidgetHostControl : UserControl
{
    public DockWidgetHostControl()
    {
        InitializeComponent();
    }
}

public sealed class DockWidgetItem
{
    public required IWidget Widget { get; init; }
    public required UIElement CompactView { get; init; }
}