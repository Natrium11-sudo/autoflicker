# AutoFlicker

**Der Klicker, der einfach klickt.** Ein Autoklicker für Windows 10 und 11: portabel oder installiert, keine Admin-Rechte, kein Netzwerk.

[![Release](https://img.shields.io/github/v/release/Natrium11-sudo/autoflicker?label=Download&color=8b7bff)](https://github.com/Natrium11-sudo/autoflicker/releases/latest)
[![Lizenz](https://img.shields.io/badge/Lizenz-MIT-35d07f)](LICENSE)
[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-2ab8ff)](#)

![AutoFlicker im Neon-Theme](screenshots/01-simple-neon.png)

---

## Zwei Wege

| Weg | Datei | Was du machst |
| --- | --- | --- |
| **Installieren** | [AutoFlicker-Setup-1.1.0.exe](https://github.com/Natrium11-sudo/autoflicker/releases/download/v1.1.0/AutoFlicker-Setup-1.1.0.exe) | Installer starten, durchklicken, fertig. Startmenü-Eintrag und Desktop-Verknüpfung (abwählbar). Keine Admin-Rechte nötig. |
| **Portabel** | [AutoFlicker-Windows-x64.exe](https://github.com/Natrium11-sudo/autoflicker/releases/latest/download/AutoFlicker-Windows-x64.exe) | Doppelklick auf die Datei. Keine Installation, läuft auch vom USB-Stick. |

**Deinstallieren:** Einstellungen → Apps → Installierte Apps → **AutoFlicker** → Deinstallieren. Deine Einstellungen unter `%APPDATA%\AutoFlicker` bleiben erhalten.

---

## Sofort loslegen

1. **Herunterladen:** [Installer](https://github.com/Natrium11-sudo/autoflicker/releases/download/v1.1.0/AutoFlicker-Setup-1.1.0.exe) oder [portable EXE](https://github.com/Natrium11-sudo/autoflicker/releases/latest/download/AutoFlicker-Windows-x64.exe).
2. **Starten:** Installer durchklicken oder die portable EXE doppelklicken. Fertig.
3. **F6** drücken. Es klickt. Nochmal **F6** oder **F8** drücken. Es hört auf.

Mehr musst du nicht wissen. Alles andere ist optional.

> Windows zeigt beim ersten Start vielleicht eine blaue Warnung ("Windows hat den PC geschützt"). Das ist normal bei neuen, nicht signierten Programmen. Klicke auf **Weitere Informationen → Trotzdem ausführen**. Wie das genau geht, steht weiter unten unter [SmartScreen](#windows-smartscreen).

---

## Screenshots

| Einfach-Ansicht (Mitternacht) | Profi-Ansicht |
| --- | --- |
| ![Einfach](screenshots/02-simple-midnight.png) | ![Profi](screenshots/04-pro-midnight.png) |

| Tageslicht-Theme | Vaporwave-Theme |
| --- | --- |
| ![Tageslicht](screenshots/03-simple-daylight.png) | ![Vaporwave](screenshots/05-pro-vaporwave.png) |

---

## Modi

| Modus | Was er macht |
| --- | --- |
| **Einzelklick** | Klickt in deiner Geschwindigkeit. Der Allrounder. |
| **Turbo** | Bis zu 1000 Klicks pro Sekunde. Für alles, was schnell sein muss. |
| **Zufall** | Zufällige Pausen und zufällige Position in einem Bereich. Sieht menschlich aus. |
| **Sequenz** | Nimmt mehrere Klickpunkte mit eigenen Pausen auf und spielt sie ab. |
| **Halten** | Hält die Maustaste gedrückt, bis du stoppst. Für Crafting und Spiele. |
| **Toggle** | Ein Hotkey schaltet dauerhaft an, derselbe Hotkey schaltet aus. |

---

## Alle Funktionen

**Klicken**
- Links-, Rechts- oder Mittelklick
- Einzelklick oder Doppelklick
- Klicks pro Sekunde (0,1 – 1000) oder Intervall in Millisekunden
- Klick-Haltedauer einstellbar (wie lange die Taste gedrückt bleibt)
- Unbegrenzt klicken oder feste Anzahl
- Am Mauszeiger klicken oder an einer festen Position
- Position per Knopfdruck übernehmen, mit Anzeige der Koordinaten
- Funktioniert im Hintergrund, auch wenn das Fenster nicht vorne ist

**Profi**
- Zufallsabweichung beim Intervall (0 – 95 %)
- Garantie: mindestens ein Klick pro X Millisekunden
- Start-Verzögerung und Timer (nach Zeit automatisch stoppen)
- Pause und Weiter mitten im Lauf
- Klick-Zähler, Laufzeit und echte Klickrate live
- Klick-Sequenzen aufnehmen, abspielen, speichern, laden, wiederholen
- Profile speichern, laden, löschen, als JSON exportieren und importieren
- Alle Einstellungen bleiben nach dem Schließen erhalten
- Globale Hotkeys frei wählbar, Notfall-Stopp immer verfügbar
- Tray-Symbol (optional) und "Fenster immer im Vordergrund"
- Deutsch und Englisch, sofort umschaltbar

**Design**
- 12 Themes: Mitternacht, Neon, Matrix, Königsgold, Ozean, Sonnenuntergang, Vaporwave, Wald, Glas, Tageslicht, Inferno, Polarlicht
- Theme wechselt sofort, ohne Neustart
- Eigene Akzentfarbe per Hex-Code (z. B. `#FF6AD5`)
- Eigene Titelleiste, große klare Buttons, scharfe Schrift auf jeder Bildschirmgröße (DPI-bewusst)

---

## Installation und Deinstallation

Der Installer arbeitet **pro Benutzer** und braucht keine Admin-Rechte. Der Standardordner ist `%LOCALAPPDATA%\AutoFlicker`, also zum Beispiel `C:\Users\Jonte\AppData\Local\AutoFlicker`.

- **Sprache:** Deutsch zuerst, Englisch zur Auswahl im Installer.
- **Desktop-Verknüpfung:** Häkchen im Installer, standardmäßig an.
- **Startmenü:** Eintrag **AutoFlicker** wird angelegt.
- **Update:** Eine ältere Version wird ersetzt. Die Einstellungen unter `%APPDATA%\AutoFlicker` bleiben erhalten.
- **Deinstallation:** Einstellungen → Apps → Installierte Apps → **AutoFlicker** → Deinstallieren. Programm und Verknüpfungen gehen weg, die Einstellungen bleiben liegen.

Wer nichts installieren will, nimmt die portable EXE. Sie speichert ihre Einstellungen im selben Ordner `%APPDATA%\AutoFlicker` und kann jederzeit gelöscht werden.

---

## Hotkeys

| Taste | Funktion |
| --- | --- |
| **F6** | Start und Stopp |
| **F7** | Pause und Weiter |
| **F8** | Notfall-Stopp (stoppt immer, auch beim Zufalls-Modus) |

Alle drei Hotkeys kannst du im Reiter **Profi → Hotkeys** ändern: in das Feld klicken und die neue Tastenkombination drücken (z. B. `Ctrl+Shift+K`). Die Hotkeys gelten in jedem Programm, auch im Vollbild.

---

## Sequenzen aufnehmen

1. Reiter **Profi** öffnen.
2. **Aufnahme starten** drücken.
3. Mit der Maus auf dem Bildschirm klicken. Jeder Klick wird ein Schritt mit Position, Taste und Pause.
4. **Aufnahme stoppen** drücken.
5. Positionen und Pausen in der Liste anpassen: X, Y, Taste (Klick auf den Namen wechselt), Pause, Doppelklick.
6. Modus **Sequenz** wählen und **Start** drücken.

---

## Profile

Ein Profil speichert alle Einstellungen und die Sequenz. Praktisch, wenn du für verschiedene Spiele verschiedene Klickraten brauchst.

- **Speichern:** Namen eintippen, **Speichern** drücken.
- **Laden:** Profil in der Liste anklicken, **Laden** drücken.
- **Export / Import:** als JSON-Datei weitergeben oder sichern.

---

## Windows SmartScreen

Weder die EXE noch der Installer sind signiert (ein Zertifikat kostet Geld pro Jahr). Deshalb warnt Windows beim ersten Start. Das Programm ist harmlos: kein Netzwerk, keine Telemetrie, kein Installer im Hintergrund, keine Admin-Rechte.

So startest du trotzdem:

1. Es erscheint **"Windows hat den PC geschützt"**.
2. Klicke auf **Weitere Informationen**.
3. Klicke auf **Trotzdem ausführen**.

Alternativ: Rechtsklick auf die Datei → **Eigenschaften** → unten **Entsperren** anhaken → **OK**. Danach startet sie ohne Nachfrage.

Wenn dein Browser die Datei blockiert: im Download-Menü **Behalten** wählen.

---

## Datenschutz

- Kein Internetzugriff, keine Telemetrie, keine Konten, keine Werbung.
- Einstellungen liegen nur auf deinem PC: `%APPDATA%\AutoFlicker\settings.json`.
- Portabel: die EXE läuft aus jedem Ordner. Du kannst sie auf einen USB-Stick legen.

---

## Für Entwickler

Technik: **C# / .NET 8** mit **WPF** (eigene Titelleiste, eigenes Theme-System). Gebaut wird eine einzelne, portable Windows-EXE mit `PublishSingleFile` und `SelfContained` – auf dem Ziel-PC muss nichts installiert werden, auch kein .NET. Der Installer kommt von **Inno Setup** und installiert pro Benutzer.

```
src/AutoFlicker.Core     Logik ohne UI: Intervalle, Limits, Sequenzen, Hotkeys, Themes, Texte, Speicherung
src/AutoFlicker.App      WPF-Oberfläche, Maus-Eingabe, globale Hotkeys, Tray, Screenshots
installer/autoflicker.iss  Inno-Setup-Skript für den Installer
tests/AutoFlicker.Tests  Unit-Tests für die Kernlogik
tools/IconGen            erzeugt das App-Icon
```

```powershell
dotnet test tests/AutoFlicker.Tests/AutoFlicker.Tests.csproj
dotnet run --project src/AutoFlicker.App          # nur unter Windows
dotnet publish src/AutoFlicker.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Der Workflow [`.github/workflows/build.yml`](.github/workflows/build.yml) läuft auf `windows-latest`: Tests, Build, Installer mit Inno Setup, Smoke-Test (startet die EXE und rendert die Screenshots), Release mit beiden Dateien unter dem Tag `v1.1.0`.

Der Screenshot-Modus ist eingebaut: `AutoFlicker.exe --screenshots <ordner>` rendert die Oberfläche in allen Themes, ohne dass ein Desktop nötig ist.

---

## Lizenz

[MIT](LICENSE) – mach damit, was du willst. Gemacht für Jonte.
