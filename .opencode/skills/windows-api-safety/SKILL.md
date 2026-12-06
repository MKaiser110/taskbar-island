---
name: windows-api-safety
description: Regeln für Win32-Interop, WinRT und Fensterstyles. Bei jedem Windows-API-Aufruf nutzen.
---
- P/Invoke-Signaturen aus offizieller Doku ableiten, nicht aus dem Gedächtnis.
- Handles und COM-Objekte kapseln (SafeHandle, IDisposable) und sicher freigeben.
- Undokumentierte APIs und Fensterklassen als "UNSICHER:" kennzeichnen und vor Nutzung nachfragen.
- UI-Thread nie blockieren. Module laufen mit async/await.
- Keine Dauer-Render-Loop im Idle, wenig Allokationen in Animationspfaden.
