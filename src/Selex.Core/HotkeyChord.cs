namespace Selex.Core;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

public readonly record struct HotkeyChord(KeyModifiers Modifiers, int KeyCode)
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;
    public const uint ModNoRepeat = 0x4000;

    private const int VkSpace = 0x20;
    private const int VkF1 = 0x70;
    private const int VkF12 = 0x7B;
    private const int VkF24 = 0x87;

    private static readonly HashSet<int> ModifierVirtualKeys =
    [
        0x10, // VK_SHIFT
        0x11, // VK_CONTROL
        0x12, // VK_MENU
        0x5B, // VK_LWIN
        0x5C, // VK_RWIN
        0xA0, // VK_LSHIFT
        0xA1, // VK_RSHIFT
        0xA2, // VK_LCONTROL
        0xA3, // VK_RCONTROL
        0xA4, // VK_LMENU
        0xA5, // VK_RMENU
    ];

    private static readonly Dictionary<string, int> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Space"] = VkSpace,
        ["Tab"] = 0x09,
        ["Enter"] = 0x0D,
        ["Escape"] = 0x1B,
        ["Esc"] = 0x1B,
        ["Backspace"] = 0x08,
        ["Delete"] = 0x2E,
        ["Del"] = 0x2E,
        ["Insert"] = 0x2D,
        ["Ins"] = 0x2D,
        ["Home"] = 0x24,
        ["End"] = 0x23,
        ["PageUp"] = 0x21,
        ["PageDown"] = 0x22,
        ["Left"] = 0x25,
        ["Up"] = 0x26,
        ["Right"] = 0x27,
        ["Down"] = 0x28,
        [";"] = 0xBA,
        ["="] = 0xBB,
        [","] = 0xBC,
        ["-"] = 0xBD,
        ["."] = 0xBE,
        ["/"] = 0xBF,
        ["`"] = 0xC0,
        ["["] = 0xDB,
        ["\\"] = 0xDC,
        ["]"] = 0xDD,
        ["'"] = 0xDE,
    };

    private static readonly Dictionary<int, string> KeyNames = BuildKeyNames();

    public static HotkeyChord Default => new(KeyModifiers.Alt, 'Z');

    public bool IsValid
    {
        get
        {
            if (KeyCode <= 0 || ModifierVirtualKeys.Contains(KeyCode))
            {
                return false;
            }

            if (Modifiers == KeyModifiers.None)
            {
                return KeyCode is >= VkF1 and <= VkF12;
            }

            return true;
        }
    }

    public uint ToWin32Modifiers()
    {
        uint flags = ModNoRepeat;
        if (Modifiers.HasFlag(KeyModifiers.Alt)) flags |= ModAlt;
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) flags |= ModControl;
        if (Modifiers.HasFlag(KeyModifiers.Shift)) flags |= ModShift;
        if (Modifiers.HasFlag(KeyModifiers.Win)) flags |= ModWin;
        return flags;
    }

    public string ToDisplayString() => FormatParts(" + ");

    public override string ToString() => FormatParts("+");

    private string FormatParts(string separator)
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(KeyModifiers.Win)) parts.Add("Win");
        parts.Add(FormatKeyCode(KeyCode));
        return string.Join(separator, parts);
    }

    public static string FormatKeyCode(int keyCode)
    {
        if (keyCode is >= 'A' and <= 'Z')
        {
            return ((char)keyCode).ToString();
        }

        if (keyCode is >= '0' and <= '9')
        {
            return ((char)keyCode).ToString();
        }

        if (keyCode is >= VkF1 and <= VkF24)
        {
            return $"F{keyCode - VkF1 + 1}";
        }

        if (KeyNames.TryGetValue(keyCode, out var name))
        {
            return name;
        }

        return $"0x{keyCode:X2}";
    }

    public static bool TryParse(string? raw, out HotkeyChord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var parts = raw.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        var modifiers = KeyModifiers.None;
        int? keyCode = null;

        foreach (var part in parts)
        {
            if (TryParseModifier(part, out var mod))
            {
                modifiers |= mod;
                continue;
            }

            if (keyCode is not null)
            {
                return false;
            }

            if (!TryParseKeyCode(part, out var parsedKey))
            {
                return false;
            }

            keyCode = parsedKey;
        }

        if (keyCode is null)
        {
            return false;
        }

        var candidate = new HotkeyChord(modifiers, keyCode.Value);
        if (!candidate.IsValid)
        {
            return false;
        }

        chord = candidate;
        return true;
    }

    private static bool TryParseModifier(string token, out KeyModifiers modifier)
    {
        modifier = token.ToLowerInvariant() switch
        {
            "ctrl" or "control" => KeyModifiers.Ctrl,
            "alt" or "menu" => KeyModifiers.Alt,
            "shift" => KeyModifiers.Shift,
            "win" or "windows" or "meta" => KeyModifiers.Win,
            _ => KeyModifiers.None,
        };
        return modifier != KeyModifiers.None;
    }

    private static bool TryParseKeyCode(string token, out int keyCode)
    {
        keyCode = 0;

        if (token.Length == 1)
        {
            var ch = char.ToUpperInvariant(token[0]);
            if (ch is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                keyCode = ch;
                return true;
            }
        }

        if (token.Length is 2 or 3 && (token[0] == 'F' || token[0] == 'f'))
        {
            if (int.TryParse(token.AsSpan(1), out var fNum) && fNum is >= 1 and <= 24)
            {
                keyCode = VkF1 + fNum - 1;
                return true;
            }
        }

        return NamedKeys.TryGetValue(token, out keyCode);
    }

    private static Dictionary<int, string> BuildKeyNames()
    {
        var map = new Dictionary<int, string>();
        foreach (var (name, code) in NamedKeys)
        {
            // Keep canonical names (first entry wins when aliases share a code).
            map.TryAdd(code, name);
        }

        return map;
    }
}
