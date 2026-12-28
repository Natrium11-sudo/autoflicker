# AutoFlicker 1.1.0

Zwei Wege, dasselbe Programm. Die portabel EXE bleibt unverändert, neu ist der Installer.

## Download

**AutoFlicker-Setup-1.1.0.exe** – der Installer. Keine Admin-Rechte nötig, Installation pro Benutzer.

**AutoFlicker-Windows-x64.exe** – die portable EXE. Doppelklick, fertig, keine Installation.

## Installation

1. **AutoFlicker-Setup-1.1.0.exe** starten.
2. Sprache wählen (Deutsch oder English).
3. Zielordner bestätigen. Standard ist `%LOCALAPPDATA%\AutoFlicker`.
4. Häkchen für die Desktop-Verknüpfung steht standardmäßig an.
5. **Installieren** drücken.

Der Installer legt einen Startmenü-Eintrag an und trägt sich in **Apps und Features** ein. Eine ältere Version wird ersetzt. Die eigenen Einstellungen unter `%APPDATA%\AutoFlicker` bleiben beim Update erhalten.

## Deinstallation

**Einstellungen → Apps → Installierte Apps → AutoFlicker → Deinstallieren**. Oder **Apps und Features** in der Systemsteuerung. Der Deinstaller entfernt Programm und Verknüpfungen. Die Einstellungen bleiben liegen, damit sie nach einer Neuinstallation wieder da sind.

## Funktionen

Gleiche Funktionen wie in 1.0.0, es hat sich am Programm nichts geändert.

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

Weder EXE noch Installer sind signiert. Windows SmartScreen zeigt beim ersten Start eventuell eine Warnung. Klicke auf **Weitere Informationen → Trotzdem ausführen**. Das Programm hat keinen Internetzugriff und braucht keine Admin-Rechte.

## Technik

C# / .NET 8 / WPF, self-contained single-file EXE. Der Installer wird mit Inno Setup auf `windows-latest` gebaut, ohne Admin-Rechte, pro Benutzer.

Viel Spaß, Jonte.
