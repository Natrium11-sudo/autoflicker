namespace AutoFlicker.Core;

/// <summary>A global hotkey: a virtual key plus modifier keys.</summary>
public readonly record struct Hotkey(int VirtualKey, bool Ctrl, bool Alt, bool Shift, bool Win)
{
    public bool IsValid => VirtualKey != 0;

    public static Hotkey None => default;

    /// <summary>Win32 MOD_* flags for RegisterHotKey.</summary>
    public uint Modifiers
    {
        get
        {
            uint mod = 0;
            if (Alt) mod |= 0x0001;
            if (Ctrl) mod |= 0x0002;
            if (Shift) mod |= 0x0004;
            if (Win) mod |= 0x0008;
            return mod;
        }
    }

    public override string ToString() => HotkeyParser.Format(this);
}

/// <summary>Parses and formats hotkey text such as "F6" or "Ctrl+Shift+K".</summary>
public static class HotkeyParser
{
    private static readonly Dictionary<string, int> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BACKSPACE"] = 0x08, ["TAB"] = 0x09, ["ENTER"] = 0x0D, ["RETURN"] = 0x0D, ["ESC"] = 0x1B, ["ESCAPE"] = 0x1B,
        ["SPACE"] = 0x20, ["PAGEUP"] = 0x21, ["PGUP"] = 0x21, ["PAGEDOWN"] = 0x22, ["PGDN"] = 0x22,
        ["END"] = 0x23, ["HOME"] = 0x24, ["LEFT"] = 0x25, ["UP"] = 0x26, ["RIGHT"] = 0x27, ["DOWN"] = 0x28,
        ["INSERT"] = 0x2D, ["INS"] = 0x2D, ["DELETE"] = 0x2E, ["DEL"] = 0x2E,
        ["NUMPAD0"] = 0x60, ["NUMPAD1"] = 0x61, ["NUMPAD2"] = 0x62, ["NUMPAD3"] = 0x63, ["NUMPAD4"] = 0x64,
        ["NUMPAD5"] = 0x65, ["NUMPAD6"] = 0x66, ["NUMPAD7"] = 0x67, ["NUMPAD8"] = 0x68, ["NUMPAD9"] = 0x69,
        ["MULTIPLY"] = 0x6A, ["ADD"] = 0x6B, ["SUBTRACT"] = 0x6D, ["DECIMAL"] = 0x6E, ["DIVIDE"] = 0x6F,
        ["PAUSE"] = 0x13, ["PRINTSCREEN"] = 0x2C, ["SCROLLLOCK"] = 0x91, ["CAPSLOCK"] = 0x14,
        ["`"] = 0xC0, ["-"] = 0xBD, ["="] = 0xBB, ["["] = 0xDB, ["]"] = 0xDD, ["\\"] = 0xDC, [";"] = 0xBA,
        ["'"] = 0xDE, [","] = 0xBC, ["."] = 0xBE, ["/"] = 0xBF,
    };

    /// <summary>Parses "F6", "Ctrl+Shift+K", "Alt+NumPad5" ... Returns false for unknown keys.</summary>
    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = Hotkey.None;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return false;

        bool ctrl = false, alt = false, shift = false, win = false;
        var keyPart = parts[^1];

        for (var i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToUpperInvariant())
            {
                case "CTRL": case "CONTROL": case "STRG": ctrl = true; break;
                case "ALT": alt = true; break;
                case "SHIFT": case "UMSCHALT": shift = true; break;
                case "WIN": case "WINDOWS": case "SUPER": win = true; break;
                default: return false;
            }
        }

        var vk = ResolveKey(keyPart);
        if (vk == 0) return false;

        hotkey = new Hotkey(vk, ctrl, alt, shift, win);
        return true;
    }

    private static int ResolveKey(string key)
    {
        key = key.Trim();
        if (key.Length == 1)
        {
            var c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z') return c;
            if (c is >= '0' and <= '9') return c;
        }

        if ((key.StartsWith("F", StringComparison.OrdinalIgnoreCase)) && int.TryParse(key[1..], out var fn) && fn is >= 1 and <= 24)
            return 0x70 + (fn - 1);

        return NamedKeys.TryGetValue(key, out var vk) ? vk : 0;
    }

    /// <summary>Readable form, e.g. "Ctrl+Alt+K". Returns "?" for an invalid hotkey.</summary>
    public static string Format(Hotkey hotkey)
    {
        if (!hotkey.IsValid) return "?";
        var parts = new List<string>(5);
        if (hotkey.Ctrl) parts.Add("Ctrl");
        if (hotkey.Alt) parts.Add("Alt");
        if (hotkey.Shift) parts.Add("Shift");
        if (hotkey.Win) parts.Add("Win");
        parts.Add(KeyName(hotkey.VirtualKey));
        return string.Join("+", parts);
    }

    /// <summary>Readable name for a virtual key code.</summary>
    public static string KeyName(int vk)
    {
        if (vk is >= 0x70 and <= 0x87) return "F" + (vk - 0x70 + 1);
        if (vk is >= 0x41 and <= 0x5A) return ((char)vk).ToString();
        if (vk is >= 0x30 and <= 0x39) return ((char)vk).ToString();
        foreach (var pair in NamedKeys)
        {
            if (pair.Value == vk && pair.Key != "RETURN" && pair.Key != "ESCAPE" && pair.Key != "INS" && pair.Key != "DEL"
                && pair.Key != "PGUP" && pair.Key != "PGDN")
                return pair.Key.ToUpperInvariant();
        }
        return "VK" + vk;
    }
}
