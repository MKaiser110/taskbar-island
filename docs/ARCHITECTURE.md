# Architektur: Taskbar Island

## Übersicht

```
┌─────────────────────────────────────────────────────────────────┐
│                    TaskbarIsland.App (Host)                     │
│  Generic Host, DI, Config, Logging, Lifetime, Single-Instance   │
└─────────────────────────────────────────────────────────────────┘
                              │
        ┌─────────────────────┼─────────────────────┐
        ▼                     ▼                     ▼
┌───────────────┐    ┌───────────────┐    ┌───────────────┐
│  Shell        │    │  Dock         │    │  Island       │
│  (AppBar,     │    │  (WPF UI,     │    │  (Overlay,    │
│   Taskbar     │    │   Widgets,    │    │   Animation,  │
│   Hide/Restore)│    │   Config UI)  │    │   Modules)    │
└───────┬───────┘    └───────┬───────┘    └───────┬───────┘
        │                    │                    │
        └────────────────────┼────────────────────┘
                             ▼
                    ┌─────────────────┐
                    │  Core           │
                    │  (Events,       │
                    │   Interfaces,   │
                    │   Models,       │
                    │   Services)     │
                    └─────────────────┘
```

## Projekte (Solution-Struktur)

| Projekt | Zweck | Abhängigkeiten |
|---------|-------|----------------|
| `TaskbarIsland.Core` | Domain, Interfaces, Events, Models, Base-Services | `Microsoft.Extensions.*`, `System.Text.Json` |
| `TaskbarIsland.Shell` | AppBar-Registrierung, Taskbar-Hide/Restore, Watchdog, Win32-Interop | `Core`, `Microsoft.Extensions.Hosting` |
| `TaskbarIsland.Dock` | WPF Dock-UI, Widget-Host, Config-Window, App-Icons | `Core`, `Shell`, `Widgets`, `WPF`, `Composition` |
| `TaskbarIsland.Island` | Dynamic Island Overlay, Animation (Composition API), Module-Host | `Core`, `Widgets`, `Media`, `WPF`, `Composition` |
| `TaskbarIsland.Media` | SMTC Wrapper, Medien-Metadaten, Playback-Steuerung | `Core`, `Windows.Media.Control` (WinRT) |
| `TaskbarIsland.Calendar` | CalDAV Client, Kalender-Daten, Widget-Datenquelle | `Core`, `CalDav.NET` / `HttpClient` |
| `TaskbarIsland.Widgets` | Widget-Basisklassen, Built-in Widgets (Clock, Calendar, Media, Bluetooth, Timer, Screenshot) | `Core`, `Dock`, `Island` |
| `TaskbarIsland.Config` | Config-System (JSON, Hot-Reload, Schema, Validation) | `Core`, `Microsoft.Extensions.Configuration` |
| `TaskbarIsland.App` | Entry Point, Generic Host Setup, DI-Registration, Single-Instance, Velopack-Update | Alle oben |
| `TaskbarIsland.Watchdog` | Separater Prozess: Heartbeat-Monitoring, Taskbar-Restore bei Crash | `Core` (shared), Win32 |

## Kern-Schnittstellen (Core)

### Event-Bus
```csharp
public interface IEventBus
{
    void Publish<T>(T @event) where T : IEvent;
    IDisposable Subscribe<T>(Action<T> handler) where T : IEvent;
}
// Implementation: In-Memory via System.Threading.Channels.Channel<T>
// Thread-safe, async-freundlich, keine Reflection.
```

### Widget-System
```csharp
public interface IWidget : IDisposable
{
    string Id { get; }
    string DisplayName { get; }
    WidgetSize DesiredSize { get; }
    Task InitializeAsync(IWidgetContext context);
    UIElement CreateView();           // WPF Control/UserControl
    Task OnActivateAsync();           // Island expandet
    Task OnDeactivateAsync();         // Island kollabiert
}

public interface IWidgetContext
{
    IEventBus EventBus { get; }
    IConfigService Config { get; }
    IServiceProvider Services { get; }
}

// Registrierung: MEF (System.ComponentModel.Composition) – built-in, keine extra Dependency
// [Export(typeof(IWidget))], [ExportMetadata("Id", "clock"), ExportMetadata("Order", 0)]
```

### Config-System
```csharp
public interface IConfigService : INotifyPropertyChanged
{
    AppConfig Current { get; }
    Task SaveAsync();
    event Action<AppConfig> ConfigChanged; // Hot-Reload
}

// Speicherort: %APPDATA%\TaskbarIsland\config.json
// Schema: JSON Schema (config.schema.json) für VS Code IntelliSense
// Hot-Reload: FileSystemWatcher + IOptionsMonitor Pattern
```

### Shell-Services (Taskbar & AppBar)
```csharp
public interface IAppBarService
{
    Task RegisterAsync(AppBarEdge edge, int monitorIndex); // MVP: monitorIndex = 0 (primär)
    Task SetPositionAsync(Rect bounds);
    Task UnregisterAsync();
    event Action<Rect> WorkAreaChanged; // Für maximierte Fenster
}

public interface ITaskbarVisibilityService
{
    Task HideAsync();   // Explorer Taskbar verstecken
    Task ShowAsync();   // Explorer Taskbar wieder zeigen
    bool IsHidden { get; }
    event Action<bool> VisibilityChanged;
}

// Watchdog-Kommunikation:
public interface IHeartbeatService
{
    void Start();       // Named Pipe Server starten
    void Stop();
    void Beat();        // Alle 2s "ALIVE" senden
}
```

### Media Service (SMTC)
```csharp
public interface IMediaService
{
    IReadOnlyList<MediaSession> Sessions { get; }
    MediaSession? CurrentSession { get; }
    event Action<MediaSession> SessionChanged;
    event Action<MediaProperties> PropertiesChanged;
    event Action<PlaybackInfo> PlaybackChanged;
    Task PlayAsync();
    Task PauseAsync();
    Task NextAsync();
    Task PreviousAsync();
    Task SeekAsync(TimeSpan position);
}
```

## Datenfluss & Kommunikation

```
User Input (Click, Hotkey, Hover)
         │
         ▼
┌─────────────────────────────────────┐
│         WPF UI (Dock / Island)      │
│  Commands → ViewModels → Services   │
└─────────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────┐
│           Event Bus (Core)          │
│  DockPositionChanged                │
│  IslandExpanded/Collapsed           │
│  MediaSessionChanged                │
│  FullscreenEntered/Exited           │
│  TaskbarVisibilityChanged           │
│  WidgetActivated/Deactivated        │
└─────────────────────────────────────┘
         │
    ┌────┴────┐
    ▼         ▼
Shell      Island
(AppBar)  (Overlay)
```

## Rendering & Animation (Performance)

| Ebene | Technologie | Zweck |
|-------|-------------|-------|
| **WPF UI** | Standard WPF (Retained Mode) | Widget-Content, Config-UI, Dock-Layout |
| **Blur/Backdrop** | `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE)` | Acrylic/Mica auf Fenster-Ebene |
| **Animationen** | **WinUI Composition API** (`Microsoft.Toolkit.Wpf.UI.Composition` oder `WindowsXamlHost`) | GPU-seitige Independent Animations (Spring, Morphing) |
| **Island Morphing** | `Compositor.CreateSpringVector3Animation` auf `Visual.Offset`, `Visual.Scale`, `Visual.Size` | 60/120/144 fps, keine Allokationen im Animationspfad |
| **Idle** | **Keine** `CompositionTarget.Rendering` Loop | Events-getrieben, Timer nur bei aktiver Animation |

**WICHTIG:** WPF `AnimationTimeline` nur für einfache Property-Animationen (Opacity, Color). Komplexe Morphing/Layout-Animationen **ausschließlich** über Composition API.

## Multi-Monitor & DPI (Architektur-Vorbereitung)

```csharp
// Core/Models
public sealed record MonitorInfo(
    int Index,
    string DeviceName,
    Rect Bounds,
    Rect WorkArea,
    double DpiScaleX,
    double DpiScaleY,
    bool IsPrimary
);

// Shell: IAppBarService.RegisterAsync(edge, monitorIndex)
// Dock/Island: Per-Monitor Window-Instanzen (später)
// MVP: Nur monitorIndex = 0 (primär), aber Code schreibt MonitorInfo vor

// DPI Awareness: Per-Monitor DPI v2 (SetProcessDpiAwarenessContext)
// In App.xaml.cs vor InitializeComponent():
// SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
```

## Deployment & Update (Velopack)

```
GitHub Actions Build
        │
        ▼
┌───────────────────┐
│  Velopack Pack    │  →  .nupkg + RELEASES (für Updates)
│  (Self-contained, │
│   Single-File,    │
│   Trimmed)        │
└───────────────────┘
        │
        ▼
┌───────────────────┐
│  GitHub Release   │  →  Assets: Setup.exe, RELEASES, .nupkg
│  (Draft → Publish)│
└───────────────────┘
        │
        ▼
User lädt Setup.exe → Installiert nach %LOCALAPPDATA%\TaskbarIsland
        │
        ▼
Auto-Update: App prüft bei Start GitHub Releases (Velopack)
```

**Velopack Config (in App):**
```csharp
VelopackApp.Build()
    .SetRepositoryUrl("https://github.com/<owner>/taskbar-island")
    .SetAppName("TaskbarIsland")
    .Run();
```

## Sicherheit & Robustheit

| Aspekt | Maßnahme |
|--------|----------|
| **Taskbar-Restore** | Skill `taskbar-restore`: Hide erst nach Restore-Implementierung. Watchdog-Prozess für Hard-Crash. |
| **Win32-Interop** | Skill `windows-api-safety`: P/Invoke aus Doku, `SafeHandle`, `IDisposable`, `async/await`. |
| **Credentials** | CalDAV-Passwörter **nur** im Windows Credential Manager (DPAPI). Nie in Config/Logs. |
| **Single-Instance** | Named Mutex `Global\TaskbarIsland_Singleton` + Named Pipe für Args-Forwarding. |
| **Logging** | Serilog → Datei (`%APPDATA%\TaskbarIsland\logs\.txt`), Rolling, strukturiert. Keine Cloud. |
| **Exceptions** | Global Handler (`AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, `DispatcherUnhandledException`) → Log + Taskbar-Restore + Watchdog-Notify. |

## Abhängigkeiten (NuGet) – Übersicht

| Paket | Zweck | Lizenz |
|-------|-------|--------|
| `Microsoft.Extensions.Hosting` | Generic Host, DI, Config, Logging | MIT |
| `Microsoft.Extensions.Configuration.Json` | JSON Config | MIT |
| `Microsoft.Extensions.Logging` + `Serilog` + `Serilog.Sinks.File` | Logging | MIT / Apache-2.0 |
| `System.ComponentModel.Composition` | MEF (Widget-Plugins) | MIT |
| `Microsoft.Toolkit.Wpf.UI.Composition` | WinUI Composition in WPF | MIT |
| `Windows.Media.Control` (WinRT) | SMTC Medien-Steuerung | Inbox (Win10+) |
| `CalDav.NET` | CalDAV Client | MIT |
| `CredentialManagement` | Windows Credential Manager | MIT |
| `Velopack` | Auto-Update, Installer | MIT |
| `Hardcodet.NotifyIcon.Wpf` | Tray-Icon (optional, für Config-Zugriff) | MIT |

**Keine** undokumentierten APIs, keine Reflection-Hacks auf Windows-Internals ohne "UNSICHER:"-Kennzeichnung.

---

*Inspired by Fuwni/Atoll (github.com/Fuwni/dynamic-island-windows) for architectural concepts and design reference.*