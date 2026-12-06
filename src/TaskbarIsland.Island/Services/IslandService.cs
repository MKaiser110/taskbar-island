using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Island.Events;
using TaskbarIsland.Island.Islands;
using TaskbarIsland.Island.Models;
using TaskbarIsland.Island.Services;
using TaskbarIsland.Island.Widgets;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Island.Services;

public interface IIslandService
{
    event Action<IslandState>? StateChanged;
    event Action<string>? TabChanged;
    IslandState CurrentState { get; }
    Task StartAsync();
    Task StopAsync();
    Task ToggleAsync();
    Task ExpandAsync(IslandExpandTrigger trigger = IslandExpandTrigger.Hotkey);
    Task CollapseAsync(IslandCollapseTrigger trigger = IslandCollapseTrigger.Hotkey);
    Task HideAsync();
    Task ShowAsync();
    Task SwitchTabAsync(string tabId);
    Task SwitchTabAsync(int delta);
}

public sealed class IslandService : IIslandService, IDisposable
{
    private readonly ILogger<IslandService> _logger;
    private readonly IslandConfig _config;
    private readonly IEventBus _eventBus;
    private readonly ICompositionAnimationService _animationService;
    private readonly IFullscreenDetector _fullscreenDetector;
    private readonly IGameModeService _gameModeService;
    private readonly IFlickUpDetector _flickUpDetector;
    private readonly IHotkeyListener _hotkeyListener;
    private readonly IIslandModuleRegistry _moduleRegistry;
    private readonly IslandOverlayWindow _overlayWindow;

    private IslandState _currentState = IslandState.Hidden;
    private readonly List<IslandTab> _tabs = new();
    private int _selectedTabIndex = 0;
    private bool _disposed;

    public event Action<IslandState>? StateChanged;
    public event Action<string>? TabChanged;

    public IslandState CurrentState => _currentState;

    public IslandService(
        ILogger<IslandService> logger,
        IOptions<IslandConfig> config,
        IOptions<AppearanceConfig> appearanceConfig,
        IEventBus eventBus,
        ICompositionAnimationService animationService,
        IFullscreenDetector fullscreenDetector,
        IGameModeService gameModeService,
        IFlickUpDetector flickUpDetector,
        IHotkeyListener hotkeyListener,
        IIslandModuleRegistry moduleRegistry,
        IslandOverlayWindow overlayWindow)
    {
        _logger = logger;
        _config = config.Value;
        _eventBus = eventBus;
        _animationService = animationService;
        _fullscreenDetector = fullscreenDetector;
        _gameModeService = gameModeService;
        _flickUpDetector = flickUpDetector;
        _hotkeyListener = hotkeyListener;
        _moduleRegistry = moduleRegistry;
        _overlayWindow = overlayWindow;

        _animationService.UpdateAnimationParameters(AnimationParameters.FromConfig(appearanceConfig.Value.Animation));

        _fullscreenDetector.FullscreenStateChanged += OnFullscreenStateChanged;
        _gameModeService.GameModeDataUpdated += OnGameModeDataUpdated;
        _flickUpDetector.FlickUpDetected += OnFlickUp;
        _flickUpDetector.FlickDownDetected += OnFlickDown;
        _hotkeyListener.HotkeyPressed += OnHotkeyPressed;

        _overlayWindow.TabItems = _tabs;
        _overlayWindow.SelectedTabIndex = _selectedTabIndex;
    }

    public async Task StartAsync()
    {
        _logger.LogInformation("IslandService starting");

        InitializeTabs();
        await _animationService.InitializeAsync(_overlayWindow);

        _overlayWindow.Visibility = Visibility.Visible;
        await SetStateAsync(IslandState.Compact, IslandExpandTrigger.Hotkey);

        _logger.LogInformation("IslandService started");
    }

    public async Task StopAsync()
    {
        _logger.LogInformation("IslandService stopping");

        await SetStateAsync(IslandState.Hidden);
        _overlayWindow.Visibility = Visibility.Collapsed;

        _logger.LogInformation("IslandService stopped");
    }

    public async Task ToggleAsync()
    {
        switch (_currentState)
        {
            case IslandState.Hidden:
            case IslandState.Compact:
                await ExpandAsync();
                break;
            case IslandState.Expanded:
                await CollapseAsync();
                break;
        }
    }

    public async Task ExpandAsync(IslandExpandTrigger trigger = IslandExpandTrigger.Hotkey)
    {
        if (_currentState == IslandState.Expanded) return;

        _logger.LogDebug("Expanding island (trigger: {Trigger})", trigger);
        await SetStateAsync(IslandState.Expanded, trigger);
    }

    public async Task CollapseAsync(IslandCollapseTrigger trigger = IslandCollapseTrigger.Hotkey)
    {
        if (_currentState == IslandState.Hidden) return;

        _logger.LogDebug("Collapsing island (trigger: {Trigger})", trigger);

        if (_currentState == IslandState.Expanded)
        {
            await SetStateAsync(IslandState.Compact, collapseTrigger: trigger);
        }
        else
        {
            await SetStateAsync(IslandState.Hidden, collapseTrigger: trigger);
        }
    }

    public async Task HideAsync()
    {
        if (_currentState == IslandState.Hidden) return;
        await SetStateAsync(IslandState.Hidden);
    }

    public async Task ShowAsync()
    {
        if (_currentState != IslandState.Hidden) return;
        await SetStateAsync(IslandState.Compact);
    }

    public async Task SwitchTabAsync(string tabId)
    {
        var index = _tabs.FindIndex(t => t.Id == tabId);
        if (index >= 0 && index != _selectedTabIndex)
        {
            _selectedTabIndex = index;
            _overlayWindow.SelectedTabIndex = index;
            UpdateSelectedTabContent();
            TabChanged?.Invoke(tabId);
            _eventBus.Publish(new IslandTabChangedEvent
            {
                OldTabId = _tabs[_selectedTabIndex].Id,
                NewTabId = tabId
            });
        }
    }

    public async Task SwitchTabAsync(int delta)
    {
        if (_tabs.Count <= 1) return;

        var newIndex = (_selectedTabIndex + delta + _tabs.Count) % _tabs.Count;
        await SwitchTabAsync(_tabs[newIndex].Id);
    }

    private void InitializeTabs()
    {
        _tabs.Clear();
        var moduleTabs = _moduleRegistry.GetIslandTabs();

        foreach (var tab in moduleTabs)
        {
            _tabs.Add(tab);
        }

        if (_tabs.Count > 0)
        {
            _selectedTabIndex = 0;
            UpdateSelectedTabContent();
        }

        _overlayWindow.TabItems = _tabs;
    }

    private void UpdateSelectedTabContent()
    {
        if (_selectedTabIndex >= 0 && _selectedTabIndex < _tabs.Count)
        {
            var tab = _tabs[_selectedTabIndex];

            if (!tab.IsLoaded)
            {
                tab.Content = tab.Widget.CreateView();
                tab.IsLoaded = true;
                tab.Widget.OnActivateAsync().ConfigureAwait(false);
            }

            _overlayWindow.SelectedTabContent = tab.Content;
        }
    }

    private async Task SetStateAsync(IslandState newState, IslandExpandTrigger expandTrigger = IslandExpandTrigger.Hotkey, IslandCollapseTrigger? collapseTrigger = null)
    {
        if (_currentState == newState) return;

        var oldState = _currentState;
        _currentState = newState;

        _logger.LogDebug("Island state: {OldState} -> {NewState}", oldState, newState);
        _logger.LogDebug("Setting initial size and visual state...");

        try
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                _overlayWindow.SetInitialSize(oldState, newState);
                _overlayWindow.SetVisualState(newState);
            });
            _logger.LogDebug("Initial size and visual state set");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set initial size/visual state");
            throw;
        }

        if (newState == IslandState.Expanded)
        {
            _logger.LogDebug("Starting MorphToExpandedAsync");
            await _animationService.MorphToExpandedAsync(_config.ExpandedWidth, _config.ExpandedHeight, 16);
            _logger.LogDebug("MorphToExpandedAsync completed");
            UpdateSelectedTabContent();
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                _overlayWindow.ApplyStateSize(newState);
            });
        }
        else if (newState == IslandState.Compact)
        {
            if (oldState == IslandState.Expanded)
            {
                _logger.LogDebug("Starting MorphToCompactAsync (from Expanded)");
                await _animationService.MorphToCompactAsync(_config.ExpandedWidth, _config.CompactHeight, _config.CompactHeight / 2.0);
                _logger.LogDebug("MorphToCompactAsync completed");
            }
            else
            {
                _logger.LogDebug("Starting MorphToCompactAsync (from Hidden)");
                await _animationService.MorphToCompactAsync(_config.ExpandedWidth, _config.CompactHeight, _config.CompactHeight / 2.0);
                _logger.LogDebug("MorphToCompactAsync completed, starting FadeInAsync");
                await _animationService.FadeInAsync();
                _logger.LogDebug("FadeInAsync completed");
            }
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                _overlayWindow.ApplyStateSize(newState);
            });
        }
        else if (newState == IslandState.Hidden)
        {
            _logger.LogDebug("Starting FadeOutAsync");
            await _animationService.FadeOutAsync();
            _logger.LogDebug("FadeOutAsync completed");
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                _overlayWindow.SetVisualState(newState);
            });
        }

        StateChanged?.Invoke(newState);
        _eventBus.Publish(new IslandStateChangedEvent
        {
            OldState = oldState,
            NewState = newState,
            ExpandTrigger = newState == IslandState.Expanded ? expandTrigger : null,
            CollapseTrigger = collapseTrigger
        });
    }

    private void OnFullscreenStateChanged(FullscreenStateChangedEvent evt)
    {
        if (evt.IsFullscreen)
        {
            if (_currentState != IslandState.Hidden)
            {
                _ = CollapseAsync(IslandCollapseTrigger.FullscreenEntered);
            }
        }
        else
        {
            if (_currentState == IslandState.Hidden)
            {
                _ = ShowAsync();
            }
        }
    }

    private void OnGameModeDataUpdated(CompactViewData data)
    {
        _overlayWindow.CompactViewData = data;
    }

    private void OnFlickUp()
    {
        if (_currentState != IslandState.Hidden)
        {
            _ = HideAsync();
        }
    }

    private void OnFlickDown()
    {
        if (_currentState == IslandState.Hidden)
        {
            _ = ShowAsync();
        }
    }

    private void OnHotkeyPressed(string hotkeyName)
    {
        switch (hotkeyName)
        {
            case "ToggleIsland":
                _ = ToggleAsync();
                break;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _fullscreenDetector.FullscreenStateChanged -= OnFullscreenStateChanged;
        _gameModeService.GameModeDataUpdated -= OnGameModeDataUpdated;
        _flickUpDetector.FlickUpDetected -= OnFlickUp;
        _flickUpDetector.FlickDownDetected -= OnFlickDown;
        _hotkeyListener.HotkeyPressed -= OnHotkeyPressed;

        _animationService.Dispose();
        _overlayWindow.Dispose();
    }
}