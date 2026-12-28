# AutoFlicker 1.0.0

Der Klicker, der einfach klickt. Portable Windows-EXE, keine Installation, keine Admin-Rechte, kein Netzwerk.

## Download

**AutoFlicker-Windows-x64.exe** – herunterladen, Doppelklick, fertig. Windows 10 und 11, 64 Bit. .NET muss nicht installiert werden.

## In 10 Sekunden klicken

1. EXE starten.
2. Gewünschte Klicks pro Sekunde wählen (Regler oder Schnellwahl).
3. **Start** drücken oder **F6**.
4. **F8** ist der Notfall-Stopp.

## Funktionen

- Links-, Rechts- und Mittelklick, Einzel- und Doppelklick
- Klicks pro Sekunde bis 1000, Intervall in Millisekunden, Klick-Haltedauer
- Klicken am Mauszeiger oder an einer festen Position
- Modi: Einzelklick, Turbo, Zufall, Sequenz, Halten, Toggle
- Sequenz-Recorder mit eigenen Pausen für jeden Klickpunkt
- Zufallsabweichung, garantierte Mindestrate, Start-Verzögerung, Timer, Pause
- Live-Zähler, Profile speichern/laden, Export und Import als JSON
- 12 Themes, sofort umschaltbar, eigene Akzentfarbe
- Deutsch und Englisch, frei einstellbare globale Hotkeys, Tray-Symbol optional

## Windows-Warnung

Die EXE ist nicht signiert. Windows SmartScreen zeigt beim ersten Start eventuell eine Warnung. Klicke auf **Weitere Informationen → Trotzdem ausführen**. Das Programm hat keinen Internetzugriff und braucht keine Admin-Rechte. Einstellungen liegen nur unter `%APPDATA%\AutoFlicker`.

## Technik

C# / .NET 8 / WPF, self-contained single-file EXE, gebaut mit GitHub Actions auf `windows-latest`. Unit-Tests für die Kernlogik, Smoke-Test der EXE und die Screenshots entstehen im selben Workflow.

Viel Spaß, Jonte.
