using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Dock.Models;

namespace TaskbarIsland.Dock.Services;

public sealed class DragDropService
{
    private readonly ILogger<DragDropService> _logger;
    private readonly IConfigService _configService;
    private DockAppItem? _draggedItem;
    private Point _dragStartPoint;
    private bool _isDragging;

    public DragDropService(ILogger<DragDropService> logger, IConfigService configService)
    {
        _logger = logger;
        _configService = configService;
    }

    public void HandleMouseMove(object sender, MouseEventArgs e, DockAppItem item)
    {
        if (_isDragging)
        {
            var currentPosition = e.GetPosition(null);
            var distance = Math.Sqrt(
                Math.Pow(currentPosition.X - _dragStartPoint.X, 2) +
                Math.Pow(currentPosition.Y - _dragStartPoint.Y, 2));

            if (distance > SystemParameters.MinimumHorizontalDragDistance)
            {
                _isDragging = false;
                StartDrag(sender as UIElement, item);
            }
        }
    }

    public void HandleMouseLeftButtonDown(object sender, MouseButtonEventArgs e, DockAppItem item)
    {
        _draggedItem = item;
        _dragStartPoint = e.GetPosition(null);
        _isDragging = true;
    }

    public void HandleMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        _draggedItem = null;
    }

    public void HandleDragOver(object sender, DragEventArgs e, ObservableCollection<DockAppItem> items)
    {
        if (_draggedItem == null) return;

        var target = sender as FrameworkElement;
        if (target?.DataContext is DockAppItem targetItem)
        {
            var sourceIndex = items.IndexOf(_draggedItem);
            var targetIndex = items.IndexOf(targetItem);

            if (sourceIndex >= 0 && targetIndex >= 0 && sourceIndex != targetIndex)
            {
                MoveItem(items, sourceIndex, targetIndex);
            }
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    public void HandleDrop(object sender, DragEventArgs e, ObservableCollection<DockAppItem> items)
    {
        if (_draggedItem == null) return;

        var target = sender as FrameworkElement;
        if (target?.DataContext is DockAppItem targetItem)
        {
            var sourceIndex = items.IndexOf(_draggedItem);
            var targetIndex = items.IndexOf(targetItem);

            if (sourceIndex >= 0 && targetIndex >= 0 && sourceIndex != targetIndex)
            {
                MoveItem(items, sourceIndex, targetIndex);
                SaveOrder(items);
            }
        }

        _draggedItem = null;
        e.Handled = true;
    }

    public void HandlePinDrop(object sender, DragEventArgs e, ObservableCollection<DockAppItem> pinnedItems)
    {
        if (e.Data.GetDataPresent(typeof(DockAppItem)))
        {
            var item = e.Data.GetData(typeof(DockAppItem)) as DockAppItem;
            if (item != null && !item.IsPinned)
            {
                var pinnedItem = item with { IsPinned = true, Order = pinnedItems.Count };
                pinnedItems.Add(pinnedItem);
                SaveOrder(pinnedItems);
            }
        }
        else if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files?.Length > 0)
            {
                var file = files[0];
                if (File.Exists(file) && (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)))
                {
                    var newItem = new DockAppItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        DisplayName = Path.GetFileNameWithoutExtension(file),
                        ExecutablePath = file,
                        IsPinned = true,
                        Order = pinnedItems.Count
                    };
                    pinnedItems.Add(newItem);
                    SaveOrder(pinnedItems);
                }
            }
        }

        e.Handled = true;
    }

    public void HandleUnpinDrop(object sender, DragEventArgs e, ObservableCollection<DockAppItem> pinnedItems, ObservableCollection<DockAppItem> runningItems)
    {
        if (e.Data.GetDataPresent(typeof(DockAppItem)))
        {
            var item = e.Data.GetData(typeof(DockAppItem)) as DockAppItem;
            if (item != null && item.IsPinned)
            {
                var unpinnedItem = item with { IsPinned = false };
                pinnedItems.Remove(item);

                var existingRunning = runningItems.FirstOrDefault(r => r.ExecutablePath == item.ExecutablePath);
                if (existingRunning == null)
                {
                    runningItems.Add(unpinnedItem);
                }

                SaveOrder(pinnedItems);
            }
        }

        e.Handled = true;
    }

    private void StartDrag(UIElement? source, DockAppItem item)
    {
        if (source == null) return;

        var data = new DataObject();
        data.SetData(typeof(DockAppItem), item);

        DragDrop.DoDragDrop(source, data, DragDropEffects.Move);
    }

    private static void MoveItem(ObservableCollection<DockAppItem> items, int sourceIndex, int targetIndex)
    {
        var item = items[sourceIndex];
        items.RemoveAt(sourceIndex);
        items.Insert(targetIndex, item);

        for (int i = 0; i < items.Count; i++)
        {
            items[i] = items[i] with { Order = i };
        }
    }

    private void SaveOrder(ObservableCollection<DockAppItem> items)
    {
        var config = _configService.Current;
        var pinnedApps = items.Where(i => i.IsPinned).Select(i => new PinnedApp
        {
            Id = i.Id,
            DisplayName = i.DisplayName,
            ExecutablePath = i.ExecutablePath,
            Arguments = i.Arguments,
            WorkingDirectory = i.WorkingDirectory,
            Order = i.Order
        }).ToList();

        var newConfig = config with { Dock = config.Dock with { PinnedApps = pinnedApps } };
        var configService = _configService;
        configService.UpdateConfig(CreateUpdateAction(newConfig));

        _ = configService.SaveAsync();
    }

    private static Action<AppConfig> CreateUpdateAction(AppConfig newConfig)
    {
        var holder = new ConfigHolder { Config = newConfig };
        return holder.Update;
    }

    private sealed class ConfigHolder
    {
        public AppConfig Config { get; set; } = null!;
        public void Update(AppConfig _) => Config = Config;
    }
}