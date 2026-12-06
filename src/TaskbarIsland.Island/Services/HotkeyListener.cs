using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Interop;

namespace TaskbarIsland.Island.Services;

public interface IHotkeyListener
{
    event Action<string>? HotkeyPressed;
    void RegisterHotkeys(HotkeysConfig config);
}

public sealed class HotkeyListener : IHotkeyListener, IHostedService, IDisposable
{
    private readonly ILogger<HotkeyListener> _logger;
    private readonly HotkeysConfig _config;
    private readonly Window _messageWindow;
    private readonly HwndSource _hwndSource;
    private readonly Dictionary<int, string> _hotkeyIdToName = new();
    private int _nextHotkeyId = 1;
    private bool _disposed;

    public event Action<string>? HotkeyPressed;

    public HotkeyListener(ILogger<HotkeyListener> logger, IOptions<HotkeysConfig> config)
    {
        _logger = logger;
        _config = config.Value;

        _messageWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            Visibility = Visibility.Hidden
        };
        _messageWindow.Show();
        _hwndSource = PresentationSource.FromVisual(_messageWindow) as HwndSource ?? throw new InvalidOperationException("Failed to create HwndSource");
        _hwndSource.AddHook(WndProc);

        RegisterHotkeys(_config);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            if (_hotkeyIdToName.TryGetValue(id, out var name))
            {
                _logger.LogDebug("Hotkey pressed: {Name} (ID: {Id})", name, id);
                HotkeyPressed?.Invoke(name);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void RegisterHotkeys(HotkeysConfig config)
    {
        UnregisterAllHotkeys();

        RegisterIfEnabled("ToggleIsland", config.ToggleIsland);
        RegisterIfEnabled("ToggleDock", config.ToggleDock);
        RegisterIfEnabled("OpenConfig", config.OpenConfig);
        RegisterIfEnabled("CommandBar", config.CommandBar);
        RegisterIfEnabled("ScreenshotArea", config.ScreenshotArea);
        RegisterIfEnabled("ScreenshotWindow", config.ScreenshotWindow);
        RegisterIfEnabled("ScreenshotFullscreen", config.ScreenshotFullscreen);
    }

    private void RegisterIfEnabled(string name, HotkeyConfig hotkey)
    {
        if (!hotkey.Enabled || string.IsNullOrWhiteSpace(hotkey.Keys))
            return;

        var (modifiers, key) = ParseHotkey(hotkey.Keys);
        if (key == 0) return;

        var id = _nextHotkeyId++;
        var hwnd = _hwndSource.Handle;

        if (Win32.RegisterHotKey(hwnd, id, modifiers, (uint)key))
        {
            _hotkeyIdToName[id] = name;
            _logger.LogDebug("Registered hotkey: {Name} = {Keys} (ID: {Id})", name, hotkey.Keys, id);
        }
        else
        {
            var error = Marshal.GetLastWin32Error();
            _logger.LogWarning("Failed to register hotkey {Name} = {Keys}: Error {Error}", name, hotkey.Keys, error);
        }
    }

    private static (uint modifiers, int key) ParseHotkey(string keys)
    {
        uint modifiers = 0;
        int key = 0;

        var parts = keys.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            var upper = part.ToUpperInvariant();
            switch (upper)
            {
                case "WIN": case "WINDOWS": case "META": modifiers |= Win32.MOD_WIN; break;
                case "CTRL": case "CONTROL": modifiers |= Win32.MOD_CONTROL; break;
                case "ALT": modifiers |= Win32.MOD_ALT; break;
                case "SHIFT": modifiers |= Win32.MOD_SHIFT; break;
                default:
                    key = VirtualKeyFromString(upper);
                    break;
            }
        }

        return (modifiers, key);
    }

    private static int VirtualKeyFromString(string key)
    {
        return key switch
        {
            "SPACE" => 0x20,
            "ENTER" => 0x0D,
            "ESCAPE" => 0x1B,
            "TAB" => 0x09,
            "BACK" => 0x08,
            "DELETE" => 0x2E,
            "INSERT" => 0x2D,
            "HOME" => 0x24,
            "END" => 0x23,
            "PAGEUP" => 0x21,
            "PAGEDOWN" => 0x22,
            "LEFT" => 0x25,
            "UP" => 0x26,
            "RIGHT" => 0x27,
            "DOWN" => 0x28,
            "F1" => 0x70,
            "F2" => 0x71,
            "F3" => 0x72,
            "F4" => 0x73,
            "F5" => 0x74,
            "F6" => 0x75,
            "F7" => 0x76,
            "F8" => 0x77,
            "F9" => 0x78,
            "F10" => 0x79,
            "F11" => 0x7A,
            "F12" => 0x7B,
            "A" => 0x41,
            "B" => 0x42,
            "C" => 0x43,
            "D" => 0x44,
            "E" => 0x45,
            "F" => 0x46,
            "G" => 0x47,
            "H" => 0x48,
            "I" => 0x49,
            "J" => 0x4A,
            "K" => 0x4B,
            "L" => 0x4C,
            "M" => 0x4D,
            "N" => 0x4E,
            "O" => 0x4F,
            "P" => 0x50,
            "Q" => 0x51,
            "R" => 0x52,
            "S" => 0x53,
            "T" => 0x54,
            "U" => 0x55,
            "V" => 0x56,
            "W" => 0x57,
            "X" => 0x58,
            "Y" => 0x59,
            "Z" => 0x5A,
            "D0" => 0x30,
            "D1" => 0x31,
            "D2" => 0x32,
            "D3" => 0x33,
            "D4" => 0x34,
            "D5" => 0x35,
            "D6" => 0x36,
            "D7" => 0x37,
            "D8" => 0x38,
            "D9" => 0x39,
            "NUMPAD0" => 0x60,
            "NUMPAD1" => 0x61,
            "NUMPAD2" => 0x62,
            "NUMPAD3" => 0x63,
            "NUMPAD4" => 0x64,
            "NUMPAD5" => 0x65,
            "NUMPAD6" => 0x66,
            "NUMPAD7" => 0x67,
            "NUMPAD8" => 0x68,
            "NUMPAD9" => 0x69,
            _ => 0
        };
    }

    private void UnregisterAllHotkeys()
    {
        var hwnd = _hwndSource.Handle;
        foreach (var id in _hotkeyIdToName.Keys)
        {
            Win32.UnregisterHotKey(hwnd, id);
        }
        _hotkeyIdToName.Clear();
        _nextHotkeyId = 1;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("HotkeyListener starting");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("HotkeyListener stopping");
        UnregisterAllHotkeys();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        UnregisterAllHotkeys();

        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
        }

        _messageWindow.Close();
    }
}