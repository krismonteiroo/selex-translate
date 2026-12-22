namespace Selex.Core;

public static class TranslationUrlBuilder
{
    public const int MaxTextLength = 3000;

    public static string NormalizeInput(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var normalized = text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();

        if (normalized.Length > MaxTextLength)
        {
            normalized = normalized[..MaxTextLength];
        }

        return normalized;
    }

    public static string Build(
        TranslationEngine engine,
        string sourceLanguage,
        string targetLanguage,
        string text)
    {
        var clean = NormalizeInput(text);
        if (string.IsNullOrWhiteSpace(clean))
        {
            throw new ArgumentException("Text to translate cannot be empty.", nameof(text));
        }

        var source = LanguageCatalog.GetSource(sourceLanguage);
        var target = LanguageCatalog.GetTarget(targetLanguage);

        return engine switch
        {
            TranslationEngine.DeepL => BuildDeepLUrl(source.DeepLSourceCode, target.DeepLTargetCode, clean),
            TranslationEngine.YandexTranslate => BuildYandexUrl(source.Code, target.Code, clean),
            _ => BuildGoogleUrl(source.GoogleCode, target.GoogleCode, clean),
        };
    }

    private static string BuildGoogleUrl(string sourceCode, string targetCode, string text)
    {
        var encodedText = Uri.EscapeDataString(text);
        return $"https://translate.google.com/?sl={Uri.EscapeDataString(sourceCode)}&tl={Uri.EscapeDataString(targetCode)}&text={encodedText}&op=translate";
    }

    private static string BuildDeepLUrl(string sourceCode, string targetCode, string text)
    {
        // DeepL's hash router treats '/' and '\' as path delimiters inside the fragment.
        var escapedForHash = text
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("/", "\\/", StringComparison.Ordinal);

        // DeepL redirects /translator -> /en/translator (301), so target /en/translator directly.
        return $"https://www.deepl.com/en/translator#{Uri.EscapeDataString(sourceCode)}/{Uri.EscapeDataString(targetCode)}/{Uri.EscapeDataString(escapedForHash)}";
    }

    private static string BuildYandexUrl(string sourceCode, string targetCode, string text)
    {
        var yandexSource = string.Equals(sourceCode, LanguageCatalog.AutoDetectCode, StringComparison.OrdinalIgnoreCase)
            ? LanguageCatalog.AutoDetectCode
            : NormalizeYandexCode(sourceCode);
        var yandexTarget = NormalizeYandexCode(targetCode);
        var lang = $"{yandexSource}-{yandexTarget}";
        return $"https://translate.yandex.com/?lang={Uri.EscapeDataString(lang)}&text={Uri.EscapeDataString(text)}";
    }

    private static string NormalizeYandexCode(string code) => code.ToLowerInvariant() switch
    {
        "pt-pt" => "pt",
        "zh-cn" or "zh-tw" => "zh",
        _ => code.ToLowerInvariant(),
    };
}
