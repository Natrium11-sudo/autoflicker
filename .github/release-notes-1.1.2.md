# AutoFlicker 1.1.2

Dieses Update macht den Start zuverlässig: kein stilles Scheitern, keine Blockade durch alte Instanzen, das Fenster erscheint immer. Startfehler werden in %APPDATA%\AutoFlicker\startup.log geschrieben.

## Was ist neu

- **Zweiter Start holt das Fenster nach vorne.** Läuft AutoFlicker schon, zeigt der neue Start das vorhandene Fenster. Es erscheint keine falsche Meldung mehr.
- **Das Fenster ist immer sichtbar.** Eine gespeicherte Position außerhalb des Bildschirms wird erkannt. Das Fenster wird dann mittig auf der Arbeitsfläche geöffnet. Eine Mindestgröße wird immer eingehalten.
- **Alte hängende Instanz wird ersetzt.** Wenn ein alter Prozess den Start blockiert, aber kein Fenster öffnet, wird er beendet und AutoFlicker startet normal.
- **Fenster aus dem Infobereich holen.** Ein Doppelklick auf das Tray-Symbol oder ein neuer Start zeigt das Fenster wieder an.

## Download

**AutoFlicker-Setup-1.1.2.exe** – der Installer. Keine Admin-Rechte nötig, Installation pro Benutzer. Ersetzt eine ältere Version. Die Einstellungen unter `%APPDATA%\AutoFlicker` bleiben erhalten.

**AutoFlicker-Windows-x64.exe** – die portable EXE. Doppelklick, fertig, keine Installation.

## Installation

1. **AutoFlicker-Setup-1.1.2.exe** starten.
2. Sprache wählen (Deutsch oder English).
3. Zielordner bestätigen. Standard ist `%LOCALAPPDATA%\AutoFlicker`.
4. Häkchen für die Desktop-Verknüpfung steht standardmäßig an.
5. **Installieren** drücken.

## Deinstallation

**Einstellungen → Apps → Installierte Apps → AutoFlicker → Deinstallieren**. Der Deinstaller entfernt Programm und Verknüpfungen. Die Einstellungen bleiben liegen.

## Windows-Warnung

Weder EXE noch Installer sind signiert. Windows SmartScreen zeigt beim ersten Start eventuell eine Warnung. Klicke auf **Weitere Informationen → Trotzdem ausführen**. Das Programm hat keinen Internetzugriff und braucht keine Admin-Rechte.

## Technik

C# / .NET 8 / WPF, self-contained single-file EXE. Der Installer wird mit Inno Setup auf `windows-latest` gebaut, ohne Admin-Rechte, pro Benutzer. Neu sind eine benannte Single-Instance-Steuerung, eine Fenster-Suche und eine Prüfung der Fenstergrenzen gegen die Arbeitsfläche.

Viel Spaß, Jonte.
