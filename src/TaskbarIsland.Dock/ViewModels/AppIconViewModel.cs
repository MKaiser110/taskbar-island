using System.Windows.Input;
using System.Windows.Media;

using TaskbarIsland.Dock.Models;
using TaskbarIsland.Dock.Services;

namespace TaskbarIsland.Dock.ViewModels;

public sealed class AppIconViewModel
{
    private readonly DockAppItem _item;
    private readonly DragDropService _dragDropService;
    private readonly Action<DockAppItem> _pinAction;
    private readonly Action<DockAppItem> _unpinAction;
    private readonly Action<DockAppItem> _closeAction;
    private readonly Action _settingsAction;

    public AppIconViewModel(
        DockAppItem item,
        DragDropService dragDropService,
        Action<DockAppItem> pinAction,
        Action<DockAppItem> unpinAction,
        Action<DockAppItem> closeAction,
        Action settingsAction)
    {
        _item = item;
        _dragDropService = dragDropService;
        _pinAction = pinAction;
        _unpinAction = unpinAction;
        _closeAction = closeAction;
        _settingsAction = settingsAction;
    }

    public string Id => _item.Id;
    public string DisplayName => _item.DisplayName;
    public string ExecutablePath => _item.ExecutablePath;
    public string? Arguments => _item.Arguments;
    public string? WorkingDirectory => _item.WorkingDirectory;
    public bool IsPinned => _item.IsPinned;
    public bool IsRunning => _item.IsRunning;
    public int ProcessId => _item.ProcessId;
    public ImageSource? Icon => _item.Icon;
    public double IconSize => _item.IsPinned ? 48 : 44;
    public string? WindowTitle => _item.WindowTitle ?? _item.DisplayName;

    public ICommand PinCommand => new RelayCommand(_ => _pinAction(_item));
    public ICommand UnpinCommand => new RelayCommand(_ => _unpinAction(_item));
    public ICommand CloseCommand => new RelayCommand(_ => _closeAction(_item));
    public ICommand SettingsCommand => new RelayCommand(_ => _settingsAction());

    private sealed class RelayCommand(Action<object?> execute) : ICommand
    {
#pragma warning disable CS0067
        public event EventHandler? CanExecuteChanged;
#pragma warning restore CS0067
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute(parameter);
    }
}