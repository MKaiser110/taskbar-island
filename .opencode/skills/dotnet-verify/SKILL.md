---
name: dotnet-verify
description: Prüfschleife nach C#-Änderungen. Vor jedem Commit und vor jeder Fertigmeldung nutzen.
---
1. dotnet build -warnaserror
2. dotnet format --verify-no-changes. Bei Abweichung dotnet format ausführen und neu prüfen.
3. Fehler an der Ursache beheben. Nie Warnungen unterdrücken, Nullable abschalten oder Analyzer deaktivieren, um grün zu werden.
4. Am Ende berichten: was geprüft wurde, was nicht prüfbar war.
