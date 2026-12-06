# Phasenplan: Taskbar Island

## Legende
- **Ziel:** Was am Ende der Phase funktioniert
- **Deliverables:** Code, Docs, Tests
- **Testschritte:** Manuelle Tests für dich (Checkliste)
- **Risiken:** Technische Unsicherheiten, "UNSICHER:"-Punkte
- **Definition of Done:** `dotnet build -warnaserror` + `dotnet format --verify-no-changes` grün, Commits gemacht, PR erstellt

---

## Phase 0: Foundation & Decision ✅ (Abgeschlossen)
**Ziel:** Solution-Struktur, Tech-Stack-Dokumentation, Build-Pipeline, Entscheidungen protokolliert
**Deliverables:**
- `SPEC.md` (aktualisiert mit Entscheidungen)
- `docs/ARCHITECTURE.md`
- `docs/PLAN.md` (dieses Dokument)
- `Directory.Build.props`, `.editorconfig`, `.gitignore`
- Leere Solution mit 10 Projekten (Core, Shell, Dock, Island, Media, Calendar, Widgets, Config, App, Watchdog)
- Generic Host Setup in `TaskbarIsland.App` (DI, Config, Logging, Lifetime)
- Single-Instance Mutex + Named Pipe für Args-Forwarding
- Velopack-Integration (Build-Script, GitHub Actions Workflow-Entwurf)
**Testschritte:**
1. `dotnet build -warnaserror` → grün
2. `dotnet format --verify-no-changes` → grün
3. `dotnet run` → Startet, loggt Start/Stopp, beendet sauber
4. Zweite Instanz startet → fokussiert erste, exitet
**Risiken:** Niedrig
**UNSICHER:** Keine

---

## Phase 1: Shell & AppBar (Taskbar-Grundgerüst)
**Ziel:** AppBar registriert, Taskbar zuverlässig versteckt, Restore bei **allen** Szenarien, Watchdog funktionsfähig, Multi-Monitor-Modell vorbereitet (MVP: nur Primär)
**Projekte:** `TaskbarIsland.Shell`, `TaskbarIsland.Watchdog`, `TaskbarIsland.App` (Host-Integration)
**Dauer:** ~2-3 Wochen

### Deliverables
1. **AppBar-Service** (`IAppBarService`)
   - `SHAppBarMessage` P/Invoke (offizielle Signaturen aus `shellapi.h`)
   - `ABM_NEW`, `ABM_SETPOS`, `ABM_REMOVE`, `ABM_QUERYPOS`, `ABM_GETTASKBARPOS`
   - Registrierung auf primärem Monitor (Bottom), Work-Area-Update für maximierte Fenster
   - Event `WorkAreaChanged` für Dock/Island

2. **Taskbar-Visibility-Service** (`ITaskbarVisibilityService`)
   - `FindWindow("Shell_TrayWnd")` + `ShowWindow(SW_HIDE/SW_SHOW)`
   - Secondary Taskbars: `EnumWindows` → ClassName `"Shell_SecondaryTrayWnd"` + Prozess `explorer.exe`
   - Robustes Handle-Caching mit Re-Resolve bei Explorer-Restart
   - **UNSICHER:** Undokumentierte Fensterklassen – Fallback: `ITaskbarList4` falls verfügbar

3. **Restore-Strategien (Skill `taskbar-restore`)**
   - Normaler Exit: `IHostApplicationLifetime.Stopping` → `ShowAsync()`
   - Unhandled Exception: `AppDomain.UnhandledException` + `TaskScheduler.UnobservedTaskException` + `DispatcherUnhandledException` → `ShowAsync()`
   - Session End: `Microsoft.Win32.SystemEvents.SessionEnding` → `ShowAsync()`
   - Explorer-Neustart: `ShellWindows` Events (`WindowRegistered`/`WindowRevoked`) überwachen, Taskbar-HWNDs neu auflösen & zeigen
   - **Watchdog-Prozess** (`TaskbarIsland.Watchdog.exe`):
     - Named Pipe Server in Hauptprozess (`TaskbarIsland_Heartbeat`), sendet alle 2s "ALIVE"
     - Watchdog connectet, bei 3x Timeout (6s): `EnumWindows` → Taskbar-HWNDs finden → `ShowWindow(SW_SHOW)` + `SHAppBarMessage(ABM_REMOVE)`
     - Autostart via Run-Key (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) – **Velopack-Installer setzt das**

4. **Monitor-Modell (Vorbereitung)**
   - `MonitorInfo` Record (Index, DeviceName, Bounds, WorkArea, DpiScale, IsPrimary)
   - `IDisplayService` liefert Liste, primär = Index 0
   - AppBar-Service nimmt `monitorIndex` Parameter (MVP: hardcoded 0)

5. **Watchdog-EXE** (separates Projekt, self-contained, single-file, trimmed)
   - Keine WPF, nur Console/Win32
   - Heartbeat-Client + Restore-Logik

### Testschritte (Checkliste für dich)
| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | App starten | Taskbar weg, Dock-Platz reserviert (maximiertes Fenster deckt nicht Dock) |
| 2 | App normal beenden (Exit-Menü) | Taskbar sofort wieder da |
| 3 | Task-Manager → Prozess "TaskbarIsland.App" Killen | Watchdog greift nach ≤6s → Taskbar zurück |
| 4 | Task-Manager → `explorer.exe` neu starten | Taskbar zurück (ShellWindows-Event-Handler) |
| 5 | Abmelden (Win+L → Abmelden) → Anmelden | Taskbar da |
| 6 | Herunterfahren → Neustart | Taskbar da (kein Ghost-Prozess) |
| 7 | Zweite Instanz starten | Fokussiert erste, exitet sofort |
| 8 | Monitor-Wechsel (Projektion: Win+P → Nur Zweiter) | AppBar folgt (später), MVP: keine Exception |

### Risiken
- **HOCH:** Taskbar-Hide/Restore ist undokumentiert (`Shell_TrayWnd`, `Shell_SecondaryTrayWnd`). Explorer-Updates/Neustart brechen Handles.
- **HOCH:** Watchdog-Reliabilität (Named Pipe vs. Prozess-Crash, Berechtigungen, Antivirus).
- **MITTEL:** Multi-Monitor AppBar-Logik (später), Secondary Taskbar-Erkennung stabil?
- **UNSICHER:** `ITaskbarList4` als Alternative? `SetWindowPos(HWND_BOTTOM, SWP_HIDEWINDOW)` robuster?

### Definition of Done
- Alle 8 Testschritte ✅
- `dotnet build -warnaserror` + `dotnet format --verify-no-changes` grün
- Commits: `feat(shell): AppBar registration`, `feat(shell): taskbar hide/show`, `feat(watchdog): heartbeat + restore`, `feat(core): monitor model`
- PR: "Phase 1: Shell & AppBar"

---

## Phase 2: Dock UI & Widget-System
**Ziel:** WPF Dock mit Icons, Hover-Zoom, Running-Indikator, Blur, Config-gesteuert, Widget-Host (Clock, Calendar), Config-Window
**Projekte:** `TaskbarIsland.Dock`, `TaskbarIsland.Widgets`, `TaskbarIsland.Config`, `TaskbarIsland.Calendar`, `TaskbarIsland.App` (Integration)
**Dauer:** ~3-4 Wochen

### Deliverables
1. **Config-System** (`TaskbarIsland.Config`)
   - `%APPDATA%\TaskbarIsland\config.json` + `config.schema.json`
   - `IConfigService` mit `INotifyPropertyChanged`, Hot-Reload (`FileSystemWatcher`)
   - Sektionen: `Dock`, `Island`, `Widgets`, `Hotkeys`, `Appearance`, `CalDav`, `General`
   - Validation (DataAnnotations + custom)

2. **Dock-UI** (`TaskbarIsland.Dock`)
   - WPF `Window` mit `WindowStyle=None`, `AllowsTransparency=True`, `WindowChrome` (AppBar-Rand)
   - Blur: `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW)` + Fallback `ACCENT_ENABLE_BLURBEHIND`
   - App-Icons: `SHGetFileInfo` (System Image List) + Running-Indikator (Punkt/Strich unter Icon)
   - Hover-Zoom: **Composition API** (`Visual.Scale` Spring-Animation), nicht WPF `RenderTransform` (Performance)
   - Drag & Drop: Reorder, Pin/Unpin, Datei-Ablage (später)
   - Context Menu: Pin, Close, Unpin, Settings
   - Responsive: Config-Änderung (IconSize, Position, ZoomFactor) → Live-Update ohne Restart

3. **Widget-Host & Built-in Widgets** (`TaskbarIsland.Widgets`)
   - `IWidget`, `IWidgetContext`, MEF-Registration (`[Export(typeof(IWidget))]`)
   - **ClockWidget**: Zeit, Format konfigurierbar (HH:mm, HH:mm:ss), 12h/24h
   - **CalendarWidget**: CalDAV-Integration (`CalDav.NET`), Events laden, Month-View, Today-Highlight
   - Widget-Toolbar im Dock (rechts): Clock + Calendar-Button (öffnet Flyout/Calendar-View)

4. **Config-Window** (WPF, natives Fenster)
   - Tabs: General, Dock, Island, Widgets, Hotkeys, CalDAV, About
   - CalDAV: URL, User, Passwort → **speichert Passwort nur in Credential Manager** (`CredentialManagement` NuGet)
   - Live-Preview für Dock/Island-Einstellungen

5. **CalDAV-Service** (`TaskbarIsland.Calendar`)
   - `ICalendarService`: `Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(DateRange)`
   - Sync-Intervall konfigurierbar (Default 15 Min), Background-Service (`IHostedService`)
   - Offline-Cache (SQLite oder JSON), Fehler-Handling (401 → UI-Hinweis)

### Testschritte
| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | Dock zeigt laufende Apps (Explorer, Notepad, etc.) | Icons korrekt, Running-Indikator sichtbar |
| 2 | Hover über Icon → Zoom (Spring, 60fps) | Flüssig, keine Allokationen im Animationspfad |
| 3 | Klick Icon → App startet / in Vordergrund | Funktioniert, keine Focus-Probleme |
| 4 | Rechtsklick → Context Menu | Pin/Close/Unpin funktionieren, persistiert in Config |
| 5 | Config ändern (IconSize 48→64) → Live-Update | Kein Restart nötig, Dock passt sich an |
| 6 | Clock-Widget zeigt korrekte Zeit | Format aus Config, Update pro Sekunde (Timer) |
| 7 | Calendar-Widget: CalDAV-URL eintragen → Events laden | Events sichtbar, Fehler-Handling bei falscher URL/Auth |
| 8 | Config-Window öffnen → alle Tabs navigierbar | Speichern → Hot-Reload in Dock/Island |
| 9 | Blur/Transparenz auf Win11 22H2+ | Acrylic sichtbar, Fallback auf 21H2 getestet (VM) |
| 10 | Idle-Verbrauch: Dock sichtbar, nichts passiert | CPU < 0.5%, RAM < 100MB, keine Render-Loop |

### Risiken
- **HOCH:** Blur/API-Unterschiede Win11 21H2 vs 22H2+ (DWMSBT vs. ACCENT)
- **MITTEL:** Fenster-Enumeration Performance (laufende Apps erkennen), `EnumWindows` + Filter
- **MITTEL:** CalDAV-Auth-Speicherung (Credential Manager UX, Roaming?)
- **UNSICHER:** `SHGetFileInfo` für High-DPI Icons (Skalierung), `SHGetStockIconInfo` Alternative?

### Definition of Done
- Alle 10 Testschritte ✅
- `dotnet-verify` grün
- Commits: `feat(config): json + hot-reload`, `feat(dock): ui + blur + icons`, `feat(widgets): clock + calendar`, `feat(caldav): service + credential manager`, `feat(ui): config window`
- PR: "Phase 2: Dock UI & Widget-System"

---

## Phase 3: Dynamic Island Core (Overlay + Animation)
**Ziel:** Overlay-Fenster (Topmost, NoActivate, Click-Through), Spring-Morphing, Passive/Aktive Modi, Tab-System, Vollbild-Erkennung, Game Mode
**Projekt:** `TaskbarIsland.Island` (WPF + Composition Interop)
**Dauer:** ~3-4 Wochen

### Deliverables
1. **Island-Overlay-Fenster**
   - `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`
   - Position: Top-Center, `CompactHeight` (Default 36px), `ExpandedWidth` (Default 400px)
   - Blur: `DWMSBT_MAINWINDOW` (Acrylic) auf ganzem Fenster (`DwmExtendFrameIntoClientArea -1`)
   - **Click-Through Toggle:** Kompakt = `WS_EX_TRANSPARENT` AN, Expandiert = AUS (Input geht an Widgets)

2. **Animation & Morphing (Composition API)**
   - `Compositor` via `Microsoft.Toolkit.Wpf.UI.Composition` (ElementCompositionPreview)
   - `SpringVector3NaturalMotionAnimation` für: `Offset`, `Scale`, `Size` (Width/Height)
   - Morphing: Compact (80x36) ↔ Expanded (400x120) + Rounded Corners Radius
   - **Keine** WPF `DoubleAnimation` für Layout-Properties
   - Frame-Rate: `DisplayInformation.GetForCurrentView().CurrentRefreshRate` (60/120/144)

3. **State Machine (Passive ↔ Active)**
   - **Passive:** Kompakt, zeigt aktives Modul (Media playing → Titel, Timer → Countdown), Click-Through AN
   - **Active:** Expandiert, Tabs sichtbar, Click-Through AUS, Fokus auf Island-Content
   - Trigger: Klick (immer), Hover (Config: `ExpandOnHover`), Hotkey (`ToggleIsland`)
   - Close: Click-Outside (Hit-Test auf Overlay-Background), Esc, Hotkey, Focus-Loss (optional)

4. **Tab-System**
   - Horizontal: Mausrad, Touchpad-Scroll, Pfeiltasten Links/Rechts, Klick auf Indikatoren (Punkte)
   - Tab-Content: `ContentControl` + `DataTemplateSelector` pro `IWidget`
   - Lazy-Load: Tab-Content erst bei erstem Aktivieren erstellen

5. **Vollbild-Erkennung**
   - `FullscreenDetector` Service (Timer 500ms + `ShellWindows` Events)
   - Heuristik:
     1. Foreground-Fenster `GetWindowPlacement` → `SW_MAXIMIZE`
     2. Fenster-Rect == Monitor-Bounds (`GetMonitorInfo`)
     3. Exklusiv-DirectX: `IDXGIOutput` prüfen (**UNSICHER**, Anti-Cheat) → Fallback: Prozessnamen-Liste (Games, Player)
     4. Borderless: Fenster-Styles `WS_POPUP` + Bounds == Monitor
   - Event: `FullscreenEntered` → Island `Visibility=Collapsed` + `WS_EX_TRANSPARENT`
   - Event: `FullscreenExited` → Island Fade-In (Spring)

6. **Game Mode** (Default AN, Config)
   - Statt Ausblenden: Kompakte Systemlast-Anzeige (CPU/GPU/RAM %, Temperatur falls verfügbar)
   - Daten: `System.Diagnostics.PerformanceCounter` / `OpenHardwareMonitorLib` (später)

7. **Flick-Up Gesture** (Optional, Config)
   - Schnelle Maus-Bewegung nach oben (Velocity > Threshold) → Island verstecken (`Visibility=Collapsed`)
   - Wieder anzeigen: Hotkey oder Maus an oberer Kante (Hover-Zone 2px)

### Testschritte
| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | Island erscheint oben mittig, kompakt (36px) | Position korrekt, Blur sichtbar |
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

### Risiken
- **SEHR HOCH:** Overlay-Z-Order vs. andere Topmost-Apps (Game Bar, Overlay-Tools, Antivirus-Popups)
- **HOCH:** Click-Through Toggle Race-Conditions (Expand/Collapse während Klick)
- **HOCH:** Composition API Interop Stabilität in WPF (`ElementCompositionPreview`, `WindowsXamlHost`)
- **MITTEL:** Vollbild-Heuristik Falsch-Positives (Editor maximiert ≠ Vollbild)
- **UNSICHER:** Exklusives DirectX erkennen ohne Anti-Cheat-Konflikt
- **UNSICHER:** `Microsoft.Toolkit.Wpf.UI.Composition` Wartungsstatus (Community Toolkit)

### Definition of Done
- Alle 12 Testschritte ✅
- `dotnet-verify` grün
- Commits: `feat(island): overlay window + blur`, `feat(island): composition animations`, `feat(island): state machine + tabs`, `feat(island): fullscreen detection`, `feat(island): game mode + flick-up`
- PR: "Phase 3: Dynamic Island Core"

---

## Phase 4: Island Module (Built-in Widgets)
**Ziel:** Media, Bluetooth, Timer, Screenshot als Island-Tabs, vollständig steuerbar
**Projekte:** `TaskbarIsland.Media`, `TaskbarIsland.Widgets` (neue Widgets)
**Dauer:** ~2-3 Wochen

### Deliverables
1. **MediaWidget** (`TaskbarIsland.Media` + Widget)
   - SMTC (`Windows.Media.Control`): Titel, Artist, Album, Cover-Art, Position, Duration, Status
   - Controls: Play/Pause, Next/Previous, Seekbar (Drag), Volume (Slider)
   - Passive: Kompakt zeigt "♫ Titel – Artist" + Play/Pause-Button
   - Active: Full Cover, Progress, Volume, Queue (falls SMTC unterstützt)
   - Session-Wechsel: Auto-Switch zu aktiver Session, Manuell via Dropdown

2. **BluetoothWidget**
   - `Windows.Devices.Bluetooth` / `Windows.Devices.Enumeration` (WinRT)
   - Liste verbundener Geräte (Kopfhörer, Maus, Tastatur, Phone)
   - Quick-Toggle: Verbinden/Trennen (falls API erlaubt), Batterie-Status (falls GATT)
   - Passive: "🎧 WH-1000XM4 • 80%" im kompakten Zustand

3. **TimerWidget**
   - Countdown mit Presets (5, 10, 15, 25, 45, 60 Min) + Custom
   - Start/Pause/Reset, Alarm-Sound (System-Sound oder custom WAV)
   - Passive: "⏱ 24:37" im kompakten Zustand, Active: Kreis-Progress + Presets

4. **ScreenshotWidget**
   - Modi: Bereich (Drag-Rect), Fenster (Click), Vollbild, Letzter Bereich wiederholen
   - Output: Clipboard (Bitmap), Datei (`%PICTURES%\Screenshots\TaskbarIsland_yyyyMMdd_HHmmss.png`), Toast-Notification
   - Active: Mini-Preview + Buttons, Shortcut-Anzeige (Win+Shift+S Konflikt vermeiden)

5. **Widget-Infrastruktur**
   - Alle Widgets implementieren `IWidget` + `OnActivateAsync`/`OnDeactivateAsync`
   - Island-Tab-Registrierung via MEF-Metadaten (`[ExportMetadata("IslandTab", true), ExportMetadata("TabOrder", 1)]`)
   - Passive-Content: `CreateCompactView()` (optional Interface `ICompactWidget`)

### Testschritte
| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | Spotify spielt → Media-Tab zeigt Cover, Titel, Artist | Metadaten korrekt, Cover lädt |
| 2 | Media: Play/Pause/Next/Prev/Seek/Volume | Steuerung funktioniert, UI synct |
| 3 | Media Passive: Kompakt zeigt "♫ Titel – Artist" | Klick → Expand auf Media-Tab |
| 4 | Bluetooth: Kopfhörer verbunden → Widget zeigt Name + Batterie | Live-Update bei Verbinden/Trennen |
| 5 | Timer: 10 Min Preset → Start → Countdown läuft | Alarm nach 10 Min, Sound spielt |
| 6 | Timer Passive: "⏱ 09:42" in Island kompakt | Klick → Expand auf Timer-Tab |
| 7 | Screenshot: Bereich wählen → Clipboard + Datei + Toast | Bild in Paint einfügbar, Datei existiert |
| 8 | Screenshot: Fenster-Click → Screenshot dieses Fensters | Korrektes Fenster, Schatten optional |
| 9 | Tab-Reihenfolge: Media, Bluetooth, Timer, Screenshot | `TabOrder` Metadaten respektiert |
| 10 | Alle Widgets: `Dispose()` bei Island-Collapse → keine Leaks | Memory-Profiling: keine steigenden Handles |

### Risiken
- **MITTEL:** SMTC-Berechtigungen (keine, User-Mode), aber manche Player blockieren (DRM, Anti-Cheat)
- **MITTEL:** Bluetooth-Enum Performance (nicht alle 500ms scannen, Event-basiert)
- **MITTEL:** Screenshot DPI-Scaling (High-DPI Bereiche korrekt erfassen)
- **UNSICHER:** `Windows.Devices.Bluetooth` API-Zugriff aus WPF (WinRT-Interop)

### Definition of Done
- Alle 10 Testschritte ✅
- `dotnet-verify` grün
- Commits: `feat(media): smtc service + widget`, `feat(widgets): bluetooth + timer + screenshot`, `feat(island): tab integration`
- PR: "Phase 4: Island Modules"

---

## Phase 5: Polish & Extended Features
**Ziel:** Command-Bar, Drag-Drop Datei-Ablage, Clipboard-History, System-Stats, Lyrics, Config-UI vervollständigen, Auto-Update, Installer, README, Lizenz
**Dauer:** ~2-3 Wochen

### Deliverables
1. **Command-Bar** (Hotkey: `Win+Shift+Space` Default, Config)
   - Overlay (zentriert), App-Launcher (Search), Befehle (Shutdown, Restart, Sleep, Lock), Calculator, Unit-Conversion
   - Fuzzy-Search über Start-Menu/Installierte Apps (`IShellFolder` / `PackageManager`)

2. **Drag-Drop Datei-Ablage** (Island Drop-Zone)
   - Dateien auf Island ziehen → Upload-Optionen (ShareX, Imgur, Local Server, Clipboard)
   - Visual Feedback (Drop-Zone Highlight)

3. **Clipboard-History Widget**
   - `Windows.ApplicationModel.DataTransfer.Clipboard` (WinRT) + History (Cloud Clipboard API)
   - Passive: Letzter Eintrag, Active: Liste + Pin + Delete

4. **System-Stats Widget** (für Game Mode + Island)
   - CPU/GPU/RAM/Netzwerk/Disk I/O (PerformanceCounter / `System.Management`)
   - Mini-Charts (Sparkline) im Active-Modus

5. **Lyrics in der Pille** (Media-Modul)
   - Synced Lyrics via `Musixmatch` / `LRCLIB` API (Optional, Config)
   - Scrolling Text in kompakter Island

6. **Config-UI Vervollständigung**
   - Alle Settings editierbar, Validierung, Reset-Defaults, Export/Import Config
   - Monitor-Auswahl für Dock (Vorbereitung Multi-Monitor)

7. **Velopack Auto-Update + Installer**
   - GitHub Actions: Build → Pack → Release (Draft)
   - `Setup.exe` installiert nach `%LOCALAPPDATA%\TaskbarIsland`
   - Run-Key für Watchdog + App (Auto-Start Config)
   - Uninstaller sauber (Taskbar-Restore, Run-Keys entfernen)

8. **README.md + LICENSE (MIT)**
   - "Inspired by Fuwni/Atoll" Hinweis
   - Installation, Konfiguration, Entwicklung, Lizenz

9. **Logging & Diagnostics**
   - Serilog: Rolling File (`logs/taskbarisland-.txt`), strukturiert (JSON), Level: Debug (Dev) / Information (Release)
   - Crash-Report: `UnhandledException` → Log + Minidump (optional) + User-Hinweis

### Testschritte
| # | Szenario | Erwartung |
|---|----------|-----------|
| 1 | Win+Shift+Space → Command-Bar öffnet | Search funktioniert, Apps starten |
| 2 | Datei auf Island ziehen → Drop-Optionen | Upload/Clipboard funktioniert |
| 3 | Clipboard-History: Kopieren → Widget zeigt Eintrag | History persistiert, Pin funktioniert |
| 4 | System-Stats: Live-Werte im Widget | Charts aktualisieren, niedrige CPU |
| 5 | Media + Lyrics API → Text in Island | Scrollt synchron (optional) |
| 6 | Config-UI: Alle Settings änderbar + Speichern | Hot-Reload in Dock/Island |
| 7 | Installer: Setup.exe → App startet, Watchdog läuft | Auto-Start nach Reboot |
| 8 | Auto-Update: Neue Version auf GitHub → App aktualisiert sich | Velopack prüft bei Start, Update installiert |
| 9 | Uninstaller: App + Watchdog + Run-Keys + Taskbar Restore | Sauberer Zustand |
| 10 | 48h Dauerlauf (Idle + gelegentliche Nutzung) | Keine Memory-Leaks, CPU stabil, Taskbar bleibt versteckt |

### Risiken
- **MITTEL:** Velopack GitHub Releases Auth (Token in Actions Secrets)
- **MITTEL:** Command-Bar App-Enumeration Performance (Cache nötig)
- **NIEDRIG:** Clipboard-History Sync (Cloud Clipboard deaktiviert bei manchen Usern)

### Definition of Done
- Alle 10 Testschritte ✅
- `dotnet-verify` grün
- `README.md`, `LICENSE` vorhanden
- Commits: `feat(commandbar): launcher`, `feat(dragdrop): file drop`, `feat(widgets): clipboard + stats + lyrics`, `feat(installer): velopack + github actions`, `docs: readme + license`
- PR: "Phase 5: Polish & Release Prep"
- **Tag v1.0.0** nach Merge

---

## Zusammenfassung: Meilensteine

| Phase | Fokus | Geschätzt | Kritischer Pfad |
|-------|-------|-----------|-----------------|
| 0 | Foundation | ✅ Fertig | – |
| 1 | Shell & AppBar | 2-3 Wo | **Taskbar-Hide/Restore + Watchdog** |
| 2 | Dock & Widgets | 3-4 Wo | Blur + Widget-System + CalDAV |
| 3 | Island Core | 3-4 Wo | **Composition API + Vollbild-Erkennung** |
| 4 | Island Modules | 2-3 Wo | SMTC + Bluetooth + Screenshot |
| 5 | Polish & Release | 2-3 Wo | Installer + Auto-Update + Dauerlauf |

**Gesamt:** ~12-17 Wochen bis v1.0.0

---

## Offene UNSICHER-Punkte (für Phase 1-3 Recherche)

1. **Taskbar-Hide:** `Shell_TrayWnd` / `Shell_SecondaryTrayWnd` Stabilität auf Win11 23H2/24H2 testen (VMs)
2. **Composition API in WPF:** `Microsoft.Toolkit.Wpf.UI.Composition` vs. `WindowsXamlHost` vs. direkter `Windows.UI.Composition` Interop – Prototyp bauen
3. **Exklusives DirectX Vollbild:** `IDXGIOutput` Interop machbar ohne Anti-Cheat-Probleme? Alternative: Heuristik nur
4. **Watchdog Named Pipe:** Berechtigungen, Antivirus-Falsch-Positives, Reliabilität bei Hard-Crash
5. **CalDAV Credential Manager:** Roaming-Verhalten, UAC-Prompt vermeiden
6. **Velopack:** Single-File + Trimmed + Self-Contained + WPF + WinRT Interop → Trimming-Konfiguration testen

---

*Nächster Schritt: Phase 1 Branch erstellen (`git switch -c phase-1-shell-appbar`), `TaskbarIsland.Shell` + `Watchdog` implementieren.*