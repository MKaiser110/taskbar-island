# Projekt
Windows-11-Programm in C#/.NET: Dock-Taskbar-Ersatz plus Dynamic Island.
Anforderungen: SPEC.md. Architektur: docs/ARCHITECTURE.md. Phasen: docs/PLAN.md.
(Beide Docs existieren erst nach Phase 0.)

# Tech-Stack
- Framework: .NET 8 (LTS)
- UI-Framework: WPF (mit WinUI Composition API für Animationen/Blur)
- Projektstruktur: 10 Projekte (Core, Shell, Dock, Island, Media, Calendar, Widgets, Config, App, Watchdog) – siehe docs/ARCHITECTURE.md
- Build: `dotnet build -warnaserror`
- Format: `dotnet format --verify-no-changes` (bei Abweichung `dotnet format`)
- Run: `dotnet run --project src/TaskbarIsland.App` (nach Projekt-Erstellung)
- Installer/Update: Velopack + GitHub Releases
- Logging: Serilog (Datei, lokal, keine Cloud-Telemetrie)

# Arbeitsregeln
- Arbeite nur an der Phase, die im Prompt genannt wird.
- Erfinde keine API-Details. Unsicheres mit "UNSICHER:" markieren und nachfragen.
- Vor jeder Windows-API-Nutzung Signatur und Verhalten in offizieller Doku prüfen.
- Nach jeder Änderung den Skill `dotnet-verify` ausführen.
- Git-Regeln stehen im Skill `git-workflow`. Immer befolgen.
- Keine neuen NuGet-Pakete ohne kurze Begründung (Zweck, Lizenz, Alternative).
- Nie Zugangsdaten, Tokens oder CalDAV-Passwörter in Code oder Commits.
- Taskbar-Änderungen nur nach Skill `taskbar-restore`.

# Verification (dotnet-verify)
1. `dotnet build -warnaserror`
2. `dotnet format --verify-no-changes` (bei Abweichung `dotnet format` ausführen und neu prüfen)
3. Fehler an der Ursache beheben. Nie Warnungen unterdrücken, Nullable abschalten oder Analyzer deaktivieren.
4. Am Ende berichten: was geprüft wurde, was nicht prüfbar war.

# Git Workflow
- Start: `git status` prüfen (muss sauber sein), dann `git switch main && git pull && git switch -c phase-N-kurzname`
- Commits: klein, logisch getrennt, Conventional Commits (`feat:`, `fix:`, `refactor:`, `docs:`, `chore:`), vor jedem Commit `dotnet-verify`
- Nur gezielt hinzufügen (`git add <Pfade>`). `bin/`, `obj/`, Zugangsdaten, Nutzerdaten nie committen.
- Ende: `git push -u origin <branch>`, `gh pr create` mit Titel "Phase N: ...", Beschreibung: gebaut, wie getestet, bekannte Lücken, UNSICHER-Punkte. Nicht mergen.

# Taskbar Restore (Safety)
- Ausblenden nur implementieren, wenn Wiederherstellung davor fertig und getestet ist.
- Restore bei: normalem Beenden, unbehandelter Exception, Abmelden/Herunterfahren, Explorer-Neustart.
- Für Task-Kill/Absturz: unabhängigen Watchdog-Prozess vorschlagen und Alternativen nennen.
- Nach jeder Änderung Testliste liefern: Start, Beenden, Task-Manager-Kill, Explorer neu starten, Mehrfachstart.

# Windows API Safety
- P/Invoke-Signaturen aus offizieller Doku ableiten, nicht aus dem Gedächtnis.
- Handles und COM-Objekte kapseln (`SafeHandle`, `IDisposable`) und sicher freigeben.
- Undokumentierte APIs und Fensterklassen als "UNSICHER:" kennzeichnen und vor Nutzung nachfragen.
- UI-Thread nie blockieren. Module laufen mit `async/await`.
- Keine Dauer-Render-Loop im Idle, wenig Allokationen in Animationspfaden.

# Code Style (aus .editorconfig / Directory.Build.props)
- Nullable: enable, TreatWarningsAsErrors: true, LangVersion: latest
- Indent: 4 spaces, file-scoped namespaces
- Naming: PascalCase für Types/Methods/Properties, camelCase für locals/parameters, `_camelCase` für private fields, `s_camelCase` für private static fields, `IPascalCase` für Interfaces, `TPascalCase` für Type-Parameter
- Expression-bodied: accessors, indexers, properties, lambdas
- `var` nur wenn Typ offensichtlich
- `using` außerhalb von Namespaces

# Projektstatus
- Phase 0: Abgeschlossen (Architektur, Tech-Stack, Phasenplan dokumentiert)
- Nächste Phase: Phase 1 – Shell & AppBar (Taskbar-Hide/Restore, Watchdog)