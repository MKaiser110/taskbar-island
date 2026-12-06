---
name: taskbar-restore
description: Sicherheitsregeln beim Ausblenden der Windows-Taskbar. Bei jeder Änderung nutzen, die die Taskbar berührt.
---
- Ausblenden nur implementieren, wenn die Wiederherstellung davor fertig und getestet ist.
- Restore bei: normalem Beenden, unbehandelter Exception, Abmelden/Herunterfahren, Explorer-Neustart.
- Für Task-Kill und Absturz: unabhängigen Watchdog-Prozess vorschlagen und Alternativen nennen.
- Liefere nach jeder Änderung eine Testliste: Start, Beenden, Task-Manager-Kill, Explorer neu starten, Mehrfachstart.
