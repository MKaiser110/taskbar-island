# Phase 3 Implementation Plan: Dynamic Island Core (Overlay + Animation)

## Projektstatus
- **Phase 0**: ✅ Abgeschlossen (Solution, Docs, 10 Projekte als Skelett)
- **Phase 1**: ✅ In Arbeit/Abgeschlossen (Shell, AppBar, Taskbar-Hide/Restore, Watchdog)
- **Phase 2**: 🟡 Teilweise (Dock, Widgets, Config, Calendar existieren)
- **Phase 3**: ❌ **NICHT GESTARTET** – `TaskbarIsland.Island` Projekt existiert **nicht**

---

## Ziel (aus PLAN.md)
**Overlay-Fenster (Topmost, NoActivate, Click-Through), Spring-Morphing, Passive/Aktive Modi, Tab-System, Vollbild-Erkennung, Game Mode**
**Projekt:** `TaskbarIsland.Island` (WPF + Composition Interop)
**Dauer:** ~3-4 Wochen

---

## 1. NEUE DATEIEN ZU ERSTELLEN

### 1.1 Projekt-Struktur: `src/TaskbarIsland.Island/`

```
src/TaskbarIsland.Island/
├── TaskbarIsland.Island.csproj
├── Services/
│   ├── IIslandService.cs              # Interface für Island-Overlay
│   ├── IslandService.cs               # Haupt-Service (Window-Management, State Machine)
│   ├── IslandOverlayWindow.xaml       # WPF Overlay-Fenster (rahmenlos, transparent)
│   ├── IslandOverlayWindow.xaml.cs    # Code-Behind für Window-Interop
│   ├── CompositionAnimationService.cs # WinUI Composition API Wrapper
│   ├── FullscreenDetector.cs          # Vollbild-Erkennung (Timer + ShellWindows)
│   ├── GameModeService.cs             # Game Mode Logik (System-Stats statt Ausblenden)
│   ├── FlickUpDetector.cs             # Maus-Geste "schnell nach oben"
│   └── HotkeyListener.cs              # Global Hotkeys (ToggleIsland, etc.)
├── Models/
│   ├── IslandState.cs                 # Enum: Hidden, Compact, Expanded
│   ├── IslandTab.cs                   # Tab-Modell (Header, Content, Order)
│   ├── AnimationParameters.cs         # Spring-Config (Damping, Stiffness, Mass)
│   └── CompactViewData.cs             # Daten für kompakten Modus (Title, Icon, Progress)
├── Widgets/
│   ├── IslandWidgetHostControl.xaml   # Tab-Content Host (lazy-loaded ContentControl)
│   ├── IslandWidgetHostControl.xaml.cs
│   ├── IslandTabBarControl.xaml       # Tab-Indikatoren (Punkte), Scroll-Handler
│   ├── IslandTabBarControl.xaml.cs
│   └── IslandCompactViewControl.xaml  # Kompakte Ansicht (Passive Mode)
│       └── IslandCompactViewControl.xaml.cs
├── Interop/
│   ├── Win32.cs                       # P/Invoke für Overlay-Fenster-Styles
│   └── CompositionInterop.cs          # ElementCompositionPreview Helpers
├── Events/
│   ├── IslandStateChangedEvent.cs     # Event: State Changed (Hidden/Compact/Expanded)
│   ├── IslandTabChangedEvent.cs       # Event: Tab gewechselt
│   └── FullscreenStateChangedEvent.cs # Event: Vollbild Enter/Exit
├── Extensions/
│   └── IslandServiceExtensions.cs     # DI Registration
└── Islands/
    └── IslandModuleRegistry.cs        # MEF-basierte Modul-Registrierung für Island-Tabs
```

### 1.2 Core-Erweiterungen (in `TaskbarIsland.Core`)

```
src/TaskbarIsland.Core/
├── Interfaces/
│   ├── IIslandService.cs              # Interface (hier oder in Island-Projekt?)
│   ├── IFullscreenDetector.cs
│   └── IGameModeService.cs
├── Events/
│   ├── IslandStateChangedEvent.cs     # Für EventBus
│   ├── IslandTabChangedEvent.cs
│   └── FullscreenStateChangedEvent.cs
└── Models/
    └── (evtl. shared Records)
```

**Entscheidung:** Interfaces in `Core`, Implementation in `Island`. Events in `Core` für Cross-Project Kommunikation.

---

## 2. BESTEHENDE DATEIEN ZU ERWEITERN

| Datei | Änderung |
|-------|----------|
| `TaskbarIsland.slnx` | `TaskbarIsland.Island` Projekt hinzufügen |
| `src/TaskbarIsland.App/App.xaml.cs` | DI Registration für `IIslandService`, `IslandService`, `FullscreenDetector`, `GameModeService`, `HotkeyListener`; Start-Sequenz für Island-Overlay |
| `src/TaskbarIsland.Config/ConfigModels/IslandConfig.cs` | Bereits vollständig definiert (CompactHeight, ExpandedWidth, GameMode, Animation, BlurType, etc.) |
| `src/TaskbarIsland.Widgets/Interfaces/IWidget.cs` | `ICompactWidget` bereits vorhanden – nutzen |
| `src/TaskbarIsland.Widgets/WidgetHost/IslandWidgetHostControl.xaml` | Bereits Stub vorhanden – vollständig implementieren |
| `src/TaskbarIsland.Core/Interfaces/IEventBus.cs` | Events publishen (IslandStateChanged, FullscreenStateChanged) |
| `Directory.Build.props` | `Microsoft.Toolkit.Wpf.UI.Composition` PackageReference für Island-Projekt |

---

## 3. IMPLEMENTIERUNGS-SCHRITTE (Logische Reihenfolge)

### Schritt 3.1: Projekt-Skeleton & Dependencies (Tag 1-2)
1. `TaskbarIsland.Island.csproj` erstellen:
   - TargetFramework: `net8.0-windows`
   - UseWPF: true
   - PackageReferences: `Microsoft.Toolkit.Wpf.UI.Composition`, `Microsoft.Extensions.Hosting.Abstractions`, `Microsoft.Extensions.Logging.Abstractions`, `System.ComponentModel.Composition`
   - ProjectReferences: `Core`, `Widgets`, `Config`, `Media` (für Media-Widget später)
2. In `TaskbarIsland.slnx` eintragen
3. `dotnet build -warnaserror` → grün

### Schritt 3.2: Win32 Interop & Overlay Window Basis (Tag 2-4)
1. `Interop/Win32.cs` – P/Invoke Signaturen aus offizieller Doku:
   - `SetWindowLongPtr` / `GetWindowLongPtr` (GWL_EXSTYLE)
   - `SetWindowPos` (HWND_TOPMOST, SWP_NOACTIVATE)
   - `DwmExtendFrameIntoClientArea`, `DwmSetWindowAttribute` (DWMWA_SYSTEMBACKDROP_TYPE)
   - `RegisterHotKey` / `UnregisterHotKey` (für globale Hotkeys)
2. `Services/IslandOverlayWindow.xaml/.cs`:
   - `WindowStyle=None`, `AllowsTransparency=True`, `ShowInTaskbar=False`, `Topmost=True`
   - `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`
   - Position: Top-Center (Primary Monitor), Größe: `CompactHeight` × `CompactWidth` (Default 80×36)
   - Blur: `DWMSBT_MAINWINDOW` (Acrylic) via `DwmSetWindowAttribute`
   - Click-Through Toggle: `WS_EX_TRANSPARENT` zur Laufzeit umschalten (Compact=AN, Expanded=AUS)

### Schritt 3.3: Composition Animation Service (Tag 4-7)
1. `Services/CompositionAnimationService.cs`:
   - `Compositor` via `ElementCompositionPreview.GetElementVisual(window)` oder `WindowsXamlHost`
   - `SpringVector3NaturalMotionAnimation` für `Offset`, `Scale`, `Size`
   - Parameter: `DampingRatio`, `Stiffness`, `Mass` (aus `AnimationConfig`)
   - Methoden: `MorphToCompactAsync()`, `MorphToExpandedAsync()`, `FadeInAsync()`, `FadeOutAsync()`
   - **Keine** WPF `DoubleAnimation` für Layout-Properties
   - Frame-Rate: `DisplayInformation.GetForCurrentView().CurrentRefreshRate`
2. Unit-Test: Animation läuft 60+ fps, keine Allokationen im Hot-Path (Struct-basiert)

### Schritt 3.4: State Machine (Passive ↔ Active) (Tag 7-10)
1. `Models/IslandState.cs`: `Hidden`, `Compact`, `Expanded`
2. `Services/IslandService.cs` – Zentraler State Machine:
   - State: `IslandState CurrentState`
   - Transition-Logik:
     - `Hidden → Compact`: Startup, FullscreenExited, FlickUp-Show
     - `Compact → Expanded`: Click, Hover (Config), Hotkey `ToggleIsland`
     - `Expanded → Compact`: Click-Outside, Esc, Hotkey, Focus-Loss (Config), Tab-Wechsel (bleibt Expanded)
     - `Compact/Expanded → Hidden`: FullscreenEntered, FlickUp-Hide
   - Events publishen: `IslandStateChangedEvent`, `IslandTabChangedEvent`
   - Click-Through Toggle synchron mit State

### Schritt 3.5: Tab-System & Widget-Host (Tag 10-14)
1. `Widgets/IslandWidgetHostControl.xaml/.cs`:
   - `ContentControl` mit `DataTemplateSelector` pro `IWidget`
   - Lazy-Load: Tab-Content erst bei erstem Aktivieren erstellen (`OnActivateAsync`)
   - `ICompactWidget.CreateCompactView()` für Passive Mode
2. `Widgets/IslandTabBarControl.xaml/.cs`:
   - Indikatoren (Punkte) horizontal, Click → Tab-Wechsel
   - Mausrad / Touchpad-Scroll / Pfeiltasten Links/Rechts → Tab-Wechsel
   - MEF-Metadaten: `[ExportMetadata("IslandTab", true), ExportMetadata("TabOrder", 1)]`
3. `Islands/IslandModuleRegistry.cs`:
   - MEF-Catalog für `IWidget` mit `IslandTab == true`
   - Sortierung nach `TabOrder`

### Schritt 3.6: Vollbild-Erkennung (Tag 14-18)
1. `Services/FullscreenDetector.cs`:
   - Timer (Config: `DetectionIntervalMs`, Default 500ms)
   - Heuristik:
     1. Foreground Window: `GetForegroundWindow()` → `GetWindowPlacement()` → `SW_MAXIMIZE`
     2. Fenster-Rect == Monitor-Bounds (`GetMonitorInfo`)
     3. Borderless: `WS_POPUP` + Bounds == Monitor
     4. Exklusives DirectX: **UNSICHER** – `IDXGIOutput` prüfen (Anti-Cheat-Risiko) → **Fallback: Prozessnamen-Liste** (Games, Player) aus Config
   - Events: `FullscreenStateChangedEvent` (Entered/Exited, ProcessName, IsExclusive)
   - IslandService subscribt: `FullscreenEntered` → `State = Hidden`, `FullscreenExited` → `State = Compact` + Fade-In

### Schritt 3.7: Game Mode (Tag 18-21)
1. `Services/GameModeService.cs`:
   - Erbt/verwendet `FullscreenDetector`
   - Wenn `GameMode.Enabled && FullscreenExclusiveDetected`:
     - Island NICHT verstecken, sondern `State = Compact` mit System-Stats Content
     - Data: `PerformanceCounter` (CPU/GPU/RAM), später `OpenHardwareMonitorLib` für Temp
     - Update-Intervall: `SystemStatsConfig.UpdateIntervalMs` (Default 1000ms)
   - Config: `ExcludedProcesses` Liste (nicht als Game behandeln)

### Schritt 3.8: Flick-Up Gesture (Tag 21-23)
1. `Services/FlickUpDetector.cs`:
   - Global Mouse Hook (`SetWindowsHookEx(WH_MOUSE_LL)`) **ODER** Raw Input
   - Velocity-Berechnung: `dy/dt` über letzte N Samples
   - Threshold: `FlickUpVelocityThreshold` (Default 1500 px/s)
   - Action: `IslandService.Hide()` (State = Hidden)
   - Re-Show: Hotkey `ToggleIsland` OR Maus an oberer Kante (Hover-Zone 2px, Timer)

### Schritt 3.9: Hotkey Listener (Tag 23-25)
1. `Services/HotkeyListener.cs`:
   - `RegisterHotKey` / `UnregisterHotKey` (Win32)
   - Hotkeys aus Config: `ToggleIsland` (Default Win+Shift+Space), `ToggleDock`, `OpenConfig`, `CommandBar`
   - WM_HOTKEY Message Loop (in eigener Thread/Window)
   - Commands an `IslandService` / `DockService` weiterleiten

### Schritt 3.10: Integration & DI Registration (Tag 25-27)
1. `Extensions/IslandServiceExtensions.cs`:
   - `services.AddIslandServices()` → registriert alle Services als Singleton/HostedService
2. `App.xaml.cs`:
   - `services.AddIslandServices()`
   - Start-Sequenz: Nach Dock `IslandService.StartAsync()` → Overlay anzeigen
   - Shutdown: `IslandService.StopAsync()` → Overlay verstecken, Taskbar-Restore

### Schritt 3.11: Testing & Verification (Tag 27-28)
1. Alle 12 Testschritte aus PLAN.md manuell durchführen
2. `dotnet build -warnaserror` + `dotnet format --verify-no-changes`
3. Performance: Idle CPU < 0.3%, RAM < 50MB, keine Render-Loop
4. Memory-Leak-Check: Widgets `Dispose()` bei Collapse

---

## 4. RISIKEN & MITIGATION

| Risiko | Schwere | Mitigation |
|--------|---------|------------|
| **Overlay Z-Order vs. Game Bar, Overlay-Tools, AV-Popups** | SEHR HOCH | `WS_EX_TOPMOST` + `SWP_NOACTIVATE`; Fallback: `SetWindowPos(HWND_TOPMOST)` regelmäßig refreshen; Config: `ExcludedProcesses` für bekannte Konflikte |
| **Click-Through Toggle Race-Conditions** | HOCH | State Machine serialisiert Transitions; `WS_EX_TRANSPARENT` nur in `Compact` State; Input-Events in `Expanded` an Widgets routen |
| **Composition API Stabilität in WPF** | HOCH | Prototyp zuerst (Experiment-Projekt); `Microsoft.Toolkit.Wpf.UI.Composition` vs. `WindowsXamlHost` evaluieren; Fallback: WPF Animation für einfache Props |
| **Vollbild-Heuristik Falsch-Positives (Editor maximiert ≠ Vollbild)** | MITTEL | Mehrere Kriterien (Placement + Bounds + Style + Process-Whitelist); Config: `ExcludedProcesses`; `DetectBorderless` toggle |
| **Exklusives DirectX erkennen ohne Anti-Cheat-Konflikt** | UNSICHER | **Nicht implementieren** in Phase 3; Nur Prozessnamen-Heuristik + `WS_POPUP` + Bounds-Check; `IDXGIOutput` als **UNSICHER** kennzeichnen, später optional |
| **Flick-Up: Global Mouse Hook Berechtigungen/AV** | MITTEL | Optional (Config `EnableFlickUpHide`); Alternative: Raw Input (kein Hook); Default: AUS |
| **Multi-DPI Skalierung (150%+)** | MITTEL | Per-Monitor DPI v2 aktiv; `IslandOverlayWindow` DPI-Aware; Composition API nutzt physische Pixel |

---

## 5. UNSICHER-PUNKTE (Müssen vor Implementierung geklärt werden)

| # | Punkt | Klärung nötig |
|---|-------|---------------|
| 1 | **Composition API Wahl**: `Microsoft.Toolkit.Wpf.UI.Composition` (Community Toolkit, Wartungsstatus?) vs. `WindowsXamlHost` (WinUI 3, schwerer) vs. direkter `Windows.UI.Composition` Interop (Complex) | **Prototyp bauen** in `experiments/` – Performance & Stabilität vergleichen |
| 2 | **Exklusives DirectX Erkennung**: `IDXGIOutput`/`IDXGISwapChain` Interop machbar ohne Anti-Cheat-Probleme? | Recherche + Test in VM; **Entscheidung**: Nur Heuristik (Prozessnamen + Window-Styles) in Phase 3, DXGI als **UNSICHER** markieren |
| 3 | **Global Hotkeys**: `RegisterHotKey` funktioniert zuverlässig bei Win+Shift+Space? Konflikte mit Win+Shift+S (Screenshot)? | Testen; Falls Konflikt: Alternative Hotkey oder `LowLevelKeyboardHook` |
| 4 | **Click-Through Toggle Timing**: `SetWindowLongPtr(GWL_EXSTYLE)` + `SetWindowPos` – flackert es beim Umschalten? | Testen; Evtl. `SWP_FRAMECHANGED` + doppeltes Buffering |
| 5 | **FullscreenDetector Timer vs. Event-basiert**: `ShellWindows` Events + 500ms Timer – reicht das? | Testen; Evtl. `CBT Hook` (`SetWindowsHookEx(WH_CBT)`) für Fenster-Erstellung schneller |
| 6 | **Game Mode System-Stats**: `PerformanceCounter` für GPU braucht Admin? Alternative: `OpenHardwareMonitorLib` (WMI, langsamer) | Testen; CPU/RAM gehen ohne Admin; GPU-Temp evtl. nur mit OHM |
| 7 | **Widget Lazy-Load + MEF**: `OnActivateAsync` erst bei erstem Tab-Select – wie `ContentControl` Content verzögert laden? | `DataTemplateSelector` mit `ContentTemplateSelector` + `LoadContentOnDemand` Pattern |

---

## 6. TESTSZENARIEN (aus PLAN.md – Definition of Done)

| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | Island erscheint oben mittig, kompakt (36px) | Position korrekt, Blur sichtbar (Acrylic/Mica) |
| 2 | Klick → Expand (Morphing: Height 36→120, Width 80→400) | Spring-Animation, 60+ fps, keine Ruckler |
| 3 | Tab-Wechsel: Mausrad, Pfeiltasten, Indikatoren | Sofortiger Wechsel, Content lazy-loaded |
| 4 | Click-Outside (Desktop) → Collapse | Sofort, Morphing zurück |
| 5 | Hover-Expand (Config AN) → Maus über Island → Expand | Funktioniert, Config respektiert |
| 6 | YouTube Vollbild (F11) → Island weg | `FullscreenEntered` Event, Island weg |
| 7 | YouTube Vollbild verlassen → Island da | `FullscreenExited` Event, Fade-In |
| 8 | Borderless-Fullscreen (VLC, Edge Video) → Island weg | Heuristik erkennt, Island weg |
| 9 | Game Mode AN + Spiel starten (exklusiv DX) | Island zeigt Systemlast (CPU/GPU %) statt weg |
| 10 | Idle (Passive, nichts aktiv) → Verbrauch | CPU < 0.3%, RAM < 50MB, **keine** Render-Loop |
| 11 | Flick-Up (schnell nach oben) → Island versteckt | Velocity-Erkennung funktioniert |
| 12 | Multi-DPI (VM: 150% Scaling) → Island scharf | DPI-Awareness korrekt, keine Skalierungsartefakte |

---

## 7. GIT WORKFLOW (gemäß AGENTS.md)

```bash
# Start
git status  # muss sauber sein
git switch main && git pull
git switch -c phase-3-dynamic-island-core

# Commits (jeweils dotnet-verify VOR Commit)
git add <gezielte Pfade>
git commit -m "feat(island): overlay window + blur"
git commit -m "feat(island): composition animations"
git commit -m "feat(island): state machine + tabs"
git commit -m "feat(island): fullscreen detection"
git commit -m "feat(island): game mode + flick-up"

# Ende
git push -u origin phase-3-dynamic-island-core
gh pr create --title "Phase 3: Dynamic Island Core" --body "...
  Gebaut: ...
  Getestet: alle 12 Testschritte ✅
  Bekannte Lücken: ...
  UNSICHER-Punkte: 1-7 (siehe Plan)"
```

---

## 8. NUGET-PAKETE (Neu für Island-Projekt)

| Paket | Zweck | Lizenz | Begründung |
|-------|-------|--------|------------|
| `Microsoft.Toolkit.Wpf.UI.Composition` | WinUI Composition in WPF | MIT | **Standard** für GPU-Animationen; Alternative: `WindowsXamlHost` (größer) |
| `Microsoft.Windows.SDK.NET` (bereits in App) | WinRT APIs (DisplayInformation, etc.) | MIT | Für Refresh-Rate, DPI |
| `Hardcodet.NotifyIcon.Wpf` (optional) | Tray-Icon für Config-Zugriff | MIT | Falls nicht schon in Dock/App |

**Keine** undokumentierten APIs, keine Reflection-Hacks ohne "UNSICHER:"-Kennzeichnung.

---

## 9. ABHÄNGIGKEITEN ZWISCHEN SCHRITTEN

```
3.1 (Projekt) 
    → 3.2 (Win32/Window) 
        → 3.3 (Composition) 
            → 3.4 (State Machine) 
                → 3.5 (Tabs/Widgets) 
                    → 3.10 (Integration)
3.2 → 3.6 (Fullscreen) → 3.7 (Game Mode) → 3.10
3.2 → 3.8 (FlickUp) → 3.10
3.2 → 3.9 (Hotkeys) → 3.10
```

**Kritischer Pfad:** 3.1 → 3.2 → 3.3 → 3.4 → 3.5 → 3.10

---

## 10. NÄCHSTE SCHRITTE (Für dich)

1. **Prototyp Composition API** in `experiments/` bauen (klärt UNSICHER #1)
2. **DirectX Fullscreen Test** in VM (klärt UNSICHER #2)
3. **Hotkey-Konflikt Test** (Win+Shift+Space vs. Win+Shift+S) (klärt UNSICHER #3)
4. Dann: `git switch -c phase-3-dynamic-island-core` und Schritt 3.1 beginnen

---

*Baseline: SPEC.md, ARCHITECTURE.md, PLAN.md, AGENTS.md, Skills (dotnet-verify, git-workflow, taskbar-restore, windows-api-safety)*
*Inspired by Fuwni/Atoll for architectural concepts and design reference.*