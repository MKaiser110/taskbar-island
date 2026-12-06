# Spezifikation

**Rolle:** Du bist ein erfahrener C#/.NET-Entwickler mit Windows-Shell-Erfahrung (Win32-Interop, WinRT, Desktop-Composition).

**Ziel:** Entwickle ein Windows-Programm in C#/.NET, das die Windows-Taskbar ersetzt. Das Design orientiert sich stark an macOS (Dock, Dynamic Island).

## Inspiration
- Dynamic Island, sehr nahe Vorbilder: Atoll für macOS (open source, GPL v3), Atoll für Windows (github.com/Fuwni/dynamic-island-windows, WPF/C#, MIT), dazu NotchNook und Alcove.
- Atoll für Windows darf als Referenz gelesen werden. Wird Code daraus übernommen, muss der MIT-Lizenzhinweis erhalten bleiben und die Übernahme dokumentiert werden. Aus Atoll für macOS wird kein Code übernommen, nur Konzepte.
- Konzepte:
  - Hover öffnet die Island, Klick geht in die Steuerung.
  - Live Activities im kompakten Zustand.
  - Tabs im erweiterten Zustand.
  - Minimalistischer Modus.
  - Frosted Glass.
  - Docked-Modus (Island wächst aus der oberen Kante).
  - Frei verschiebbar, "Flick up" zum Verstecken.
  - Click-outside zum Schließen.
  - Game Mode (Systemlast statt Ausblenden).
  - Datei-Ablage per Drag-and-Drop.
  - Command-Bar per Hotkey.
- Für das Dock gilt das macOS Dock als Vorbild.

## Rahmenbedingungen
- Zielplattform: ausschließlich Windows 11.
- Eingabe: nur Maus, Tastatur, Touchpad. Kein Touch.
- Sprache und Laufzeit: C# auf aktuellem .NET (LTS). UI-Framework (WPF oder WinUI 3) wird vorgeschlagen und begründet.
- Die Explorer-Shell wird nicht ersetzt. Die Windows-Taskbar wird nur dauerhaft ausgeblendet. Beim Beenden oder Absturz muss sie zuverlässig wiederhergestellt werden.
- Es gilt der sauberste und stabilste technische Weg, nicht der schnellste.

## Teil 1: Taskbar (Dock-Stil)
- Eigene Leiste als Ersatz für die ausgeblendete Windows-Taskbar (AppBar-Registrierung, damit maximierte Fenster nicht darunter liegen).
- Optik an macOS Dock angelehnt: Icons, Hover-Zoom, Indikator für laufende Apps, Blur/Transparenz.
- Umfangreich konfigurierbar (Position, Größe, Transparenz, Icons, Verhalten) über eine Config-Datei (z. B. JSON), später über eine UI.
- Modulares Widget-System. Widgets kommen nach und nach, Start mit Uhrzeit und Kalender.
- Kalender-Integration ausschließlich über CalDAV-Link.

## Teil 2: Dynamic Island
- Kleine Notch oben mittig (Animationen, Morphing).
- Inhalte als Module, später erweiterbar. Erste Kandidaten: Uhrzeit, Kalender, Musik (jeder Player, der Windows-Mediensteuerung unterstützt), Bluetooth, Timer, Bildschirmfoto. Spätere Kandidaten: Downloads, Mikrofon-/Kamera-Indikator, Nicht stören, Systemstatistiken, Clipboard-Verlauf, Datei-Ablage, Akku, Lautstärke-/Helligkeits-HUD, Lyrics in der Pille.
- **Passiver Modus:** kompakte Infos, nur wenn etwas aktiv ist. Keine Interaktion.
- **Aktiver Modus:** Klick (optional Hover) erweitert die Notch. Inhalte sind steuerbar. Tab-Wechsel per Mausrad, horizontalem Scrollen, Touchpad-Geste, Pfeiltasten oder Klick auf Tab-Indikatoren. Klick außerhalb schließt.
- **Overlay:** Always-on-top, rahmenloses, transparentes Topmost-Fenster, nicht fokussierbar (kein Fokusklau, nicht in Alt-Tab).
- **Vollbild:** Bei Vollbildanwendungen (Spiele, Videos, F11) blendet sich die Notch aus und danach wieder ein, auch bei Borderless-Fullscreen. Optional ein Game Mode, der stattdessen Systemlast anzeigt. Bekannte Grenze: Bei exklusivem DirectX-Vollbild ist ein Overlay nicht möglich, dazu kommen mögliche Anti-Cheat-Probleme.
- **Performance:** Animationen mit 60 fps oder mehr (an Monitor-Refresh-Rate gekoppelt), GPU-beschleunigtes Rendering. Module laufen asynchron (async/await, keine Blockierung des UI-Threads). Minimaler CPU/GPU/RAM-Verbrauch im Idle: keine Dauer-Render-Loop im passiven Modus, wenig Allokationen in Animationspfaden (GC-Pausen vermeiden).
- Morphing von Größe und Form mit Spring-Animationen statt linearer Easings.

## Allgemeine Regel
Erfinde keine API-Details. Bei Unsicherheit, besonders bei undokumentierten Windows-11-Taskbar-APIs und Fensterklassen, kennzeichne das explizit oder frag nach.
