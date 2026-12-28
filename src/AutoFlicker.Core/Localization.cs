namespace AutoFlicker.Core;

/// <summary>All texts in German and English. One table keeps both languages in sync.</summary>
public static class Localization
{
    private static readonly (string Key, string De, string En)[] Entries =
    {
        ("app.name", "AutoFlicker", "AutoFlicker"),
        ("app.tagline", "Der Klicker, der einfach klickt.", "The clicker that just clicks."),
        ("app.version", "Version", "Version"),

        ("btn.start", "Start", "Start"),
        ("btn.stop", "Stopp", "Stop"),
        ("btn.pause", "Pause", "Pause"),
        ("btn.resume", "Weiter", "Resume"),
        ("btn.reset", "Zurücksetzen", "Reset"),
        ("btn.save", "Speichern", "Save"),
        ("btn.load", "Laden", "Load"),
        ("btn.export", "Export", "Export"),
        ("btn.import", "Import", "Import"),
        ("btn.delete", "Löschen", "Delete"),
        ("btn.add", "Hinzufügen", "Add"),
        ("btn.clear", "Leeren", "Clear"),
        ("btn.apply", "Übernehmen", "Apply"),
        ("btn.close", "Schließen", "Close"),
        ("btn.minimize", "Minimieren", "Minimize"),
        ("btn.capture", "Jetzt aufnehmen", "Capture now"),
        ("btn.record", "Aufnahme starten", "Start recording"),
        ("btn.record_stop", "Aufnahme stoppen", "Stop recording"),
        ("btn.move_here", "Hierhin klicken", "Click here"),
        ("btn.pick_on_screen", "Position auf Bildschirm wählen", "Pick position on screen"),

        ("tab.simple", "Einfach", "Simple"),
        ("tab.pro", "Profi", "Pro"),

        ("nav.modes", "Modus", "Mode"),
        ("nav.profiles", "Profile", "Profiles"),
        ("nav.design", "Design", "Design"),
        ("nav.language", "Sprache", "Language"),

        ("mode.single", "Einzelklick", "Single click"),
        ("mode.turbo", "Turbo", "Turbo"),
        ("mode.random", "Zufall", "Random"),
        ("mode.sequence", "Sequenz", "Sequence"),
        ("mode.hold", "Halten", "Hold"),
        ("mode.toggle", "Toggle", "Toggle"),
        ("mode.single.desc", "Normal klicken, mit deiner Geschwindigkeit.", "Normal clicking at your speed."),
        ("mode.turbo.desc", "Maximale Klickrate bis 1000 Klicks pro Sekunde.", "Maximum rate, up to 1000 clicks per second."),
        ("mode.random.desc", "Zufällige Pausen und Positionen, wie ein Mensch.", "Random delays and positions, like a human."),
        ("mode.sequence.desc", "Mehrere Klickpunkte aufnehmen und abspielen.", "Record several click points and play them."),
        ("mode.hold.desc", "Maustaste gedrückt halten, bis du stoppst.", "Hold the mouse button until you stop."),
        ("mode.toggle.desc", "Hotkey schaltet dauerhaft an und aus.", "The hotkey switches clicking on and off."),

        ("speed.title", "Geschwindigkeit", "Speed"),
        ("speed.cps", "Klicks pro Sekunde", "Clicks per second"),
        ("speed.interval", "Intervall", "Interval"),
        ("speed.ms", "ms", "ms"),
        ("speed.hint", "Ziehe den Regler oder tippe eine Zahl.", "Drag the slider or type a number."),
        ("speed.turbo_hint", "Turbo klickt so schnell wie möglich. Manche Spiele begrenzen das.", "Turbo clicks as fast as possible. Some games limit it."),
        ("speed.effective", "Wirklich", "Actual"),
        ("speed.interval_hint", "{0} ms pro Klick (ca.)", "{0} ms per click (approx.)"),
        ("speed.quick", "Schnellwahl", "Quick pick"),
        ("speed.slider", "Regler", "Slider"),

        ("click.title", "Maustaste", "Mouse button"),
        ("click.left", "Links", "Left"),
        ("click.right", "Rechts", "Right"),
        ("click.middle", "Mitte", "Middle"),
        ("click.kind", "Klickart", "Click type"),
        ("click.single", "Einzelklick", "Single click"),
        ("click.double", "Doppelklick", "Double click"),
        ("click.hold", "Haltedauer", "Hold duration"),
        ("click.hold_until_stop", "Gedrückt halten bis Stopp", "Hold down until stop"),

        ("pos.title", "Klick-Position", "Click position"),
        ("pos.cursor", "Am Mauszeiger", "Follow the cursor"),
        ("pos.fixed", "Feste Position", "Fixed position"),
        ("pos.capture", "Mausposition übernehmen", "Capture mouse position"),
        ("pos.captured", "Gespeichert: {0}, {1}", "Saved: {0}, {1}"),
        ("pos.none", "Noch keine Position gespeichert", "No position saved yet"),
        ("pos.x", "X", "X"),
        ("pos.y", "Y", "Y"),
        ("pos.random", "Zufällig im Umkreis", "Random within radius"),
        ("pos.radius", "Umkreis (Pixel)", "Radius (pixels)"),

        ("limits.title", "Menge und Dauer", "Amount and duration"),
        ("limits.unlimited", "Unbegrenzt klicken", "Click without limit"),
        ("limits.count", "Anzahl Klicks", "Number of clicks"),
        ("limits.duration", "Nach Zeit stoppen", "Stop after time"),
        ("limits.duration_s", "Dauer (Sekunden)", "Duration (seconds)"),
        ("limits.start_delay", "Start-Verzögerung", "Start delay"),
        ("limits.start_delay_ms", "Verzögerung (ms)", "Delay (ms)"),

        ("pro.interval", "Feinabstimmung", "Fine tuning"),
        ("pro.jitter", "Zufallsabweichung", "Random deviation"),
        ("pro.jitter_hint", "Streut jede Pause um diesen Prozentwert.", "Spreads every delay by this percentage."),
        ("pro.min_interval", "Mindestens 1 Klick pro", "At least 1 click every"),
        ("pro.min_interval_hint", "Sichert eine Mindestrate ab, auch bei Zufall.", "Guarantees a minimum rate, even with randomness."),
        ("pro.hotkeys", "Hotkeys", "Hotkeys"),
        ("pro.hotkey_start", "Start / Stopp", "Start / Stop"),
        ("pro.hotkey_pause", "Pause / Weiter", "Pause / Resume"),
        ("pro.hotkey_emergency", "Notfall-Stopp", "Emergency stop"),
        ("pro.hotkey_hint", "Klicke in ein Feld und drücke die Tastenkombination.", "Click a field and press the key combination."),
        ("pro.hotkey_invalid", "Diese Tastenkombination geht nicht.", "This key combination does not work."),
        ("pro.hotkey_taken", "Schon benutzt. Bitte eine andere wählen.", "Already in use. Please choose another one."),
        ("pro.system", "System", "System"),
        ("pro.tray", "Im Infobereich (Tray) weiterlaufen", "Keep running in the tray"),
        ("pro.topmost", "Fenster immer im Vordergrund", "Window always on top"),
        ("pro.lang", "Sprache", "Language"),
        ("pro.theme", "Design", "Design"),
        ("pro.theme_hint", "Sofort umschaltbar. Eigene Akzentfarbe unten.", "Switches instantly. Custom accent colour below."),
        ("pro.custom_accent", "Eigene Akzentfarbe", "Custom accent colour"),
        ("pro.accent_hex", "Farbe (z. B. #FF6AD5)", "Colour (e.g. #FF6AD5)"),
        ("pro.accent_reset", "Zurück zum Theme", "Back to theme"),
        ("pro.accent_hint", "Gilt sofort für alle Akzente.", "Applies to all accents right away."),
        ("pro.hotkey_start_hint", "Startet und stoppt das Klicken.", "Starts and stops clicking."),
        ("pro.hotkey_pause_hint", "Hält kurz an und macht weiter.", "Briefly pauses and continues."),
        ("pro.hotkey_emergency_hint", "Stoppt immer, egal was passiert.", "Always stops, no matter what."),

        ("seq.title", "Klick-Sequenz", "Click sequence"),
        ("seq.recorder", "Recorder", "Recorder"),
        ("seq.recorder_hint", "Aufnahme starten, dann mit der Maus klicken. Jeder Klick wird ein Schritt.", "Start recording, then click with the mouse. Each click becomes a step."),
        ("seq.recording", "Aufnahme läuft – klicke auf dem Bildschirm", "Recording – click on the screen"),
        ("seq.empty", "Noch keine Schritte. Nimm welche auf oder füge sie hinzu.", "No steps yet. Record some or add them."),
        ("seq.step", "Schritt", "Step"),
        ("seq.pos", "Position", "Position"),
        ("seq.button", "Taste", "Button"),
        ("seq.delay", "Pause danach (ms)", "Pause after (ms)"),
        ("seq.loop", "Sequenz wiederholen", "Repeat sequence"),
        ("seq.count", "{0} Schritte", "{0} steps"),
        ("seq.add_cursor", "Aktuelle Mausposition als Schritt", "Current mouse position as step"),
        ("seq.current_pos", "Mausposition: {0} · {1}", "Mouse position: {0} · {1}"),
        ("seq.double", "Doppel", "Double"),
        ("seq.remove", "Entfernen", "Remove"),

        ("stat.clicks", "Klicks", "Clicks"),
        ("stat.runtime", "Laufzeit", "Runtime"),
        ("stat.rate", "pro Sekunde", "per second"),
        ("stat.status", "Status", "Status"),
        ("stat.idle", "Bereit", "Ready"),
        ("stat.running", "Läuft", "Running"),
        ("stat.paused", "Pause", "Paused"),
        ("stat.finished", "Fertig", "Finished"),
        ("stat.countdown", "Startet in {0} s", "Starting in {0} s"),
        ("stat.live", "live", "live"),
        ("stat.progress", "Fortschritt", "Progress"),

        ("profile.title", "Profile", "Profiles"),
        ("profile.name", "Profilname", "Profile name"),
        ("profile.hint", "Speichere deine Einstellungen als Profil und lade sie später wieder.", "Save your settings as a profile and load them later."),
        ("profile.none", "Kein Profil ausgewählt", "No profile selected"),
        ("profile.saved", "Profil gespeichert", "Profile saved"),
        ("profile.loaded", "Profil geladen", "Profile loaded"),
        ("profile.deleted", "Profil gelöscht", "Profile deleted"),
        ("profile.exists", "Ein Profil mit diesem Namen gibt es schon.", "A profile with this name already exists."),
        ("profile.empty_name", "Bitte einen Namen eingeben.", "Please enter a name."),
        ("profile.export_done", "Profil exportiert", "Profile exported"),
        ("profile.import_done", "Profil importiert", "Profile imported"),
        ("profile.import_failed", "Die Datei ist kein gültiges Profil.", "The file is not a valid profile."),

        ("tray.tooltip", "AutoFlicker – {0}", "AutoFlicker – {0}"),
        ("tray.show", "Fenster anzeigen", "Show window"),
        ("tray.exit", "Beenden", "Exit"),
        ("tray.balloon_title", "AutoFlicker läuft weiter", "AutoFlicker keeps running"),
        ("tray.balloon_text", "Das Fenster ist im Infobereich. F8 stoppt jederzeit.", "The window is in the tray. F8 stops anytime."),

        ("about.title", "Über AutoFlicker", "About AutoFlicker"),
        ("about.text", "Kein Netzwerk, keine Telemetrie, keine Installation. Alle Einstellungen bleiben auf deinem PC.", "No network, no telemetry, no installation. All settings stay on your PC."),
        ("about.startup", "Tipp: F6 startet, F8 stoppt immer.", "Tip: F6 starts, F8 always stops."),
        ("about.made_by", "Gemacht für Jonte.", "Made for Jonte."),

        ("msg.saved", "Gespeichert", "Saved"),
        ("msg.error", "Etwas ist schiefgelaufen.", "Something went wrong."),
        ("msg.no_admin", "Keine Administratorrechte nötig.", "No administrator rights needed."),
        ("msg.paused", "Pausiert", "Paused"),
        ("msg.stopped", "Gestoppt", "Stopped"),
        ("msg.seq_empty", "Die Sequenz ist leer. Nimm zuerst Schritte auf.", "The sequence is empty. Record steps first."),
        ("msg.other_game", "Läuft im Hintergrund weiter, auch in Spielen.", "Keeps running in the background, also in games."),
    };

    private static readonly Dictionary<string, string> De = Build(1);
    private static readonly Dictionary<string, string> En = Build(2);

    private static Dictionary<string, string> Build(int index)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in Entries)
        {
            dict[entry.Key] = index == 1 ? entry.De : entry.En;
        }
        return dict;
    }

    public static IReadOnlyCollection<string> Keys => De.Keys;

    /// <summary>Text for a key. Falls back to German, then to the key itself.</summary>
    public static string Get(string language, string key)
    {
        var table = language == "en" ? En : De;
        if (table.TryGetValue(key, out var value)) return value;
        return De.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public static string Get(string language, string key, params object[] args)
    {
        var text = Get(language, key);
        try { return string.Format(text, args); }
        catch (FormatException) { return text; }
    }
}
