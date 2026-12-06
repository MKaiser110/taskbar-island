# Projekt
Windows-11-Programm in C#/.NET: Dock-Taskbar-Ersatz plus Dynamic Island.
Anforderungen: SPEC.md. Architektur: docs/ARCHITECTURE.md. Phasen: docs/PLAN.md.
(Beide Docs existieren erst nach Phase 0.)

# Tech-Stack
(Wird nach Phase 0 vom Modell eingetragen: Framework, Projektstruktur, Build- und Run-Befehle.)

# Arbeitsregeln
- Arbeite nur an der Phase, die im Prompt genannt wird.
- Erfinde keine API-Details. Unsicheres mit "UNSICHER:" markieren und nachfragen.
- Vor jeder Windows-API-Nutzung Signatur und Verhalten in offizieller Doku prüfen.
- Nach jeder Änderung den Skill dotnet-verify ausführen.
- Git-Regeln stehen im Skill git-workflow. Immer befolgen.
- Keine neuen NuGet-Pakete ohne kurze Begründung (Zweck, Lizenz, Alternative).
- Nie Zugangsdaten, Tokens oder CalDAV-Passwörter in Code oder Commits.
- Taskbar-Änderungen nur nach Skill taskbar-restore.

# Fertig heißt
Build ohne Warnungen, dotnet format sauber, Testschritte für den Menschen formuliert, Commits gemacht, PR erstellt.
