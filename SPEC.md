# Spezifikation

**Rolle:** Du bist ein erfahrener C#/.NET-Entwickler mit Windows-Shell-Erfahrung (Win32-Interop, WinRT, Desktop-Composition).

**Ziel:** Entwickle ein Windows-Programm in C#/.NET, das die Windows-Taskbar ersetzt. Das Design orientiert sich stark an macOS (Dock, Dynamic Island).

## Inspiration
- Dynamic Island, sehr nahe Vorbilder: Atoll für macOS (open source, GPL v3), Atoll für Windows (github.com/Fuwni/dynamic-island-windows, WPF/C#, MIT), dazu NotchNook und Alcove.
- Atoll für Windows darf als Referenz gelesen werden. **Kein Code 1:1 übernehmen.** Das Projekt dient lediglich als architektonische Inspiration und Design-Referenz (für flüssige WPF-Animationen, ein modulares Widget-System und den modernen Blur-/Overlay-Look).
- Alle Komponenten sauber und eigenständig von Grund auf neu schreiben, damit alles exakt auf eine echte Windows-Taskbar (inkl. AppBar-API) zugeschnitten ist.
- Ein kurzer „Inspired by Fuwni/Atoll“-Hinweis in der README reicht aus.

## Rahmenbedingungen
- Zielplattform: ausschließlich Windows 11.
- Eingabe: nur Maus, Tastatur, Touchpad. Kein Touch.
- Sprache und Laufzeit: C# auf aktuellem .NET (LTS). UI-Framework: **WPF** (begründet in ARCHITECTURE.md).
- Die Explorer-Shell wird nicht ersetzt. Die Windows-Taskbar wird nur dauerhaft ausgeblendet. Beim Beenden oder Absturz muss sie zuverlässig wiederhergestellt werden.
- Es gilt der sauberste und stabilste technische Weg, nicht der schnellste.
- **Deployment:** Velopack + GitHub Releases (Installer). Kein Squirrel (veraltet).
- **Sprache:** Nur Deutsch.
- **Telemetrie:** Nur lokales Datei-Logging über Serilog. Komplett auf Cloud-Telemetrie verzichten (auch als Opt-In).
- **Config-UI:** Natives WPF-Fenster (kein WebView2).
- **Game Mode:** Standardmäßig AN, aber einstellbar.

## Test-Fokus & Architektur-Vorbereitung (wichtig!)
- **MVP / Tests:** Fokus auf **Single-Monitor mit Standard-Windows-DPI-Skalierung**.
- **Architektur-Vorbereitung:** Code trotzdem sauber so strukturieren (z. B. Taskbar-Instanz pro Monitor-Modell und WPF-DPI-Awareness aktiviert), dass Multi-Monitor und unterschiedliche DPI-Werte später problemlos nachgerüstet werden können.
- **Tablet-Mode & HDR/VRR:** Vorerst komplett ausklammern bzw. auf das Standard-Verhalten von WPF verlassen.

## Teil 1: Taskbar (Dock-Stil)
- Eigene Leiste als Ersatz für die ausgeblendete Windows-Taskbar (AppBar-Registrierung, damit maximierte Fenster nicht darunter liegen).
- Optik an macOS Dock angelehnt: Icons, Hover-Zoom, Indikator für laufende Apps, Blur/Transparenz.
- Umfangreich konfigurierbar (Position, Größe, Transparenz, Icons, Verhalten) über eine Config-Datei (z. B. JSON), später über eine UI.
- **Monitor:** Initial nur primärer Monitor. Einstellbar in den Settings (Monitor-Auswahl).
- Modulares Widget-System. Widgets kommen nach und nach, Start mit Uhrzeit und Kalender.
- Kalender-Integration ausschließlich über CalDAV-Link. Credentials im Windows Credential Manager (DPAPI), niemals in Config/Code.

## Teil 2: Dynamic Island
- Kleine Notch oben mittig (Animationen, Morphing).
- Inhalte als Module, später erweiterbar. Erste Kandidaten: Uhrzeit, Kalender, Musik (jeder Player, der Windows-Mediensteuerung unterstützt), Bluetooth, Timer, Bildschirmfoto. Spätere Kandidaten: Downloads, Mikrofon-/Kamera-Indikator, Nicht stören, Systemstatistiken, Clipboard-Verlauf, Datei-Ablage, Akku, Lautstärke-/Helligkeits-HUD, Lyrics in der Pille.
- **Passiver Modus:** kompakte Infos, nur wenn etwas aktiv ist. Keine Interaktion.
- **Aktiver Modus:** Klick (optional Hover) erweitert die Notch. Inhalte sind steuerbar. Tab-Wechsel per Mausrad, horizontalem Scrollen, Touchpad-Geste, Pfeiltasten oder Klick auf Tab-Indikatoren. Klick außerhalb schließt.
- **Overlay:** Always-on-top, rahmenloses, transparentes Topmost-Fenster, nicht fokussierbar (kein Fokusklau, nicht in Alt-Tab).
- **Vollbild:** Bei Vollbildanwendungen (Spiele, Videos, F11) blendet sich die Notch aus und danach wieder ein, auch bei Borderless-Fullscreen. Game Mode (Standard AN) zeigt stattdessen Systemlast an. Bekannte Grenze: Bei exklusivem DirectX-Vollbild ist ein Overlay nicht möglich, dazu kommen mögliche Anti-Cheat-Probleme.
- **Performance:** Animationen mit 60 fps oder mehr (an Monitor-Refresh-Rate gekoppelt), GPU-beschleunigtes Rendering. Module laufen asynchron (async/await, keine Blockierung des UI-Threads). Minimaler CPU/GPU/RAM-Verbrauch im Idle: keine Dauer-Render-Loop im passiven Modus, wenig Allokationen in Animationspfaden (GC-Pausen vermeiden).
- Morphing von Größe und Form mit Spring-Animationen statt linearer Easings.

## Allgemeine Regel
Erfinde keine API-Details. Bei Unsicherheit, besonders bei undokumentierten Windows-11-Taskbar-APIs und Fensterklassen, kennzeichne das explizit oder frag nach.