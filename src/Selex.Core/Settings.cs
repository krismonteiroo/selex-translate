using System.Text.Json.Serialization;

namespace Selex.Core;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TranslationEngine
{
    GoogleTranslate,
    DeepL,
}

public sealed record LanguageOption(
    string Code,
    string DisplayName,
    string GoogleCode,
    string DeepLSourceCode,
    string DeepLTargetCode);

public static class LanguageCatalog
{
    public const string AutoDetectCode = "auto";
    public const string DefaultTargetCode = "pt";

    public static IReadOnlyList<LanguageOption> All { get; } =
    [
        new("auto", "Auto-detect", "auto", "auto", "en-us"),
        new("pt", "Portuguese (Brazil)", "pt", "pt", "pt-br"),
        new("pt-pt", "Portuguese (Portugal)", "pt-PT", "pt", "pt-pt"),
        new("en", "English", "en", "en", "en-us"),
        new("es", "Spanish", "es", "es", "es"),
        new("fr", "French", "fr", "fr", "fr"),
        new("de", "German", "de", "de", "de"),
        new("it", "Italian", "it", "it", "it"),
        new("ja", "Japanese", "ja", "ja", "ja"),
        new("ko", "Korean", "ko", "ko", "ko"),
        new("zh-cn", "Chinese (Simplified)", "zh-CN", "zh", "zh-hans"),
        new("ru", "Russian", "ru", "ru", "ru"),
        new("nl", "Dutch", "nl", "nl", "nl"),
        new("pl", "Polish", "pl", "pl", "pl"),
    ];

    public static IReadOnlyList<LanguageOption> SourceLanguages => All;

    public static IReadOnlyList<LanguageOption> TargetLanguages { get; } =
        All.Where(l => !string.Equals(l.Code, AutoDetectCode, StringComparison.OrdinalIgnoreCase)).ToList();

    private static readonly Dictionary<string, LanguageOption> ByCode =
        All.ToDictionary(l => l.Code, StringComparer.OrdinalIgnoreCase);

    public static bool IsValidSource(string? code) =>
        !string.IsNullOrWhiteSpace(code) && ByCode.ContainsKey(code);

    public static bool IsValidTarget(string? code) =>
        !string.IsNullOrWhiteSpace(code) &&
        !string.Equals(code, AutoDetectCode, StringComparison.OrdinalIgnoreCase) &&
        ByCode.ContainsKey(code);

    public static LanguageOption GetSource(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var option) ? option : ByCode[AutoDetectCode];

    public static LanguageOption GetTarget(string? code) =>
        code is not null && IsValidTarget(code) ? ByCode[code] : ByCode[DefaultTargetCode];
}

public sealed record SelexSettings
{
    public const int MinPopupWidth = 240;
    public const int MaxPopupWidth = 900;
    public const int MinPopupHeight = 160;
    public const int MaxPopupHeight = 800;
    public const int MinZoomPercent = 60;
    public const int MaxZoomPercent = 150;

    public TranslationEngine Engine { get; init; } = TranslationEngine.GoogleTranslate;
    public string SourceLanguage { get; init; } = LanguageCatalog.AutoDetectCode;
    public string TargetLanguage { get; init; } = LanguageCatalog.DefaultTargetCode;
    public string Hotkey { get; init; } = HotkeyChord.Default.ToString();
    public int PopupWidth { get; init; } = 360;
    public int PopupHeight { get; init; } = 240;
    public int PopupZoomPercent { get; init; } = 90;
    public bool AutoScrollToAnswer { get; init; } = true;
    public bool CloseOnClickOutside { get; init; } = true;
    public bool CloseOnEscape { get; init; } = true;
    public bool StartWithWindows { get; init; } = false;

    public static SelexSettings CreateDefault() => new();

    public HotkeyChord GetHotkeyChord() =>
        HotkeyChord.TryParse(Hotkey, out var chord) ? chord : HotkeyChord.Default;

    public SelexSettings Normalize()
    {
        var engine = Enum.IsDefined(Engine) ? Engine : TranslationEngine.GoogleTranslate;
        var source = LanguageCatalog.IsValidSource(SourceLanguage)
            ? LanguageCatalog.GetSource(SourceLanguage).Code
            : LanguageCatalog.AutoDetectCode;
        var target = LanguageCatalog.IsValidTarget(TargetLanguage)
            ? LanguageCatalog.GetTarget(TargetLanguage).Code
            : LanguageCatalog.DefaultTargetCode;
        var hotkey = HotkeyChord.TryParse(Hotkey, out var parsed)
            ? parsed.ToString()
            : HotkeyChord.Default.ToString();

        return this with
        {
            Engine = engine,
            SourceLanguage = source,
            TargetLanguage = target,
            Hotkey = hotkey,
            PopupWidth = Math.Clamp(PopupWidth, MinPopupWidth, MaxPopupWidth),
            PopupHeight = Math.Clamp(PopupHeight, MinPopupHeight, MaxPopupHeight),
            PopupZoomPercent = Math.Clamp(PopupZoomPercent, MinZoomPercent, MaxZoomPercent),
        };
    }
}
