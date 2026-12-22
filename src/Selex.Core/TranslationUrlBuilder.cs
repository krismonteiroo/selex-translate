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

        return $"https://www.deepl.com/translator#{Uri.EscapeDataString(sourceCode)}/{Uri.EscapeDataString(targetCode)}/{Uri.EscapeDataString(escapedForHash)}";
    }
}
