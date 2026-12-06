---
name: git-workflow
description: Branch-, Commit- und Pull-Request-Regeln. Zu Beginn und Ende jeder Aufgabe sowie bei jedem Commit nutzen.
---
Start einer Phase:
1. git status prüfen, muss sauber sein. Sonst stoppen und fragen.
2. git switch main, git pull, git switch -c phase-N-kurzname

Während der Arbeit:
- Nie direkt auf main committen.
- Kleine, logisch getrennte Commits. Vor jedem Commit dotnet-verify.
- Conventional Commits: feat:, fix:, refactor:, docs:, chore:
- Nur gezielt hinzufügen (git add <Pfade>). bin/, obj/, Zugangsdaten und Nutzerdaten nie committen.

Ende einer Phase:
1. git push -u origin <branch> (Rückfrage ist erwartet)
2. gh pr create mit Titel "Phase N: ..." und Beschreibung: gebaut, wie getestet, bekannte Lücken, UNSICHER-Punkte.
3. Nicht mergen. Das macht der Mensch nach seinem Test.

Verboten: Force-Push, git reset --hard ohne Rückfrage, Historie umschreiben, Branch löschen, Repo-Einstellungen ändern.
