using Selex.Core;

namespace Selex.Tests;

public sealed class TranslationUrlBuilderTests
{
    [Fact]
    public void Build_GoogleTranslate_FormatsStandardQueryUrl()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.GoogleTranslate,
            "auto",
            "pt",
            "break a leg");

        Assert.Equal(
            "https://translate.google.com/?sl=auto&tl=pt&text=break%20a%20leg&op=translate",
            url);
    }

    [Fact]
    public void Build_GoogleTranslate_EncodesReservedAndUnicodeCharacters()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.GoogleTranslate,
            "en",
            "pt-pt",
            "a & b #c ?d %e +f /g\nλ = 50 µm");

        Assert.StartsWith("https://translate.google.com/?sl=en&tl=pt-PT&text=", url);
        Assert.EndsWith("&op=translate", url);
        Assert.Contains("%26", url);
        Assert.Contains("%23", url);
        Assert.Contains("%3F", url);
        Assert.Contains("%25", url);
        Assert.Contains("%2B", url);
        Assert.Contains("%2F", url);
        Assert.Contains("%0A", url);
        Assert.Contains(Uri.EscapeDataString("λ = 50 µm"), url);
    }

    [Fact]
    public void Build_GoogleTranslate_EncodesPortugueseAccentedWords()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.GoogleTranslate,
            "auto",
            "pt",
            "coração não é ação, você");

        Assert.StartsWith("https://translate.google.com/?sl=auto&tl=pt&text=", url);
        Assert.EndsWith("&op=translate", url);
        Assert.Contains(Uri.EscapeDataString("coração não é ação, você"), url);
    }

    [Fact]
    public void Build_GoogleTranslate_TrimsOuterBlankLinesAndCapsLength()
    {
        var longText = "\r\n  " + new string('a', TranslationUrlBuilder.MaxTextLength + 500) + "  \r\n";

        var url = TranslationUrlBuilder.Build(
            TranslationEngine.GoogleTranslate,
            "auto",
            "pt",
            longText);

        var expectedText = new string('a', TranslationUrlBuilder.MaxTextLength);
        Assert.Equal(
            $"https://translate.google.com/?sl=auto&tl=pt&text={expectedText}&op=translate",
            url);
    }

    [Fact]
    public void Build_DeepL_MapsPtToPtBrAndEscapesSlashes()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.DeepL,
            "auto",
            "pt",
            "read/write | a\\b");

        Assert.Equal(
            "https://www.deepl.com/en/translator#auto/pt-BR/read%5C%2Fwrite%20%7C%20a%5C%5Cb",
            url);
    }

    [Fact]
    public void Build_DeepL_UsesConfiguredSourceAndTargetCodes()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.DeepL,
            "en",
            "es",
            "good morning");

        Assert.Equal(
            "https://www.deepl.com/en/translator#en/es/good%20morning",
            url);
    }

    [Fact]
    public void Build_YandexTranslate_WithAutoSource_UsesTargetOnlyLangParam()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.YandexTranslate,
            "auto",
            "pt",
            "break a leg");

        Assert.Equal(
            "https://translate.yandex.com/?lang=auto-pt&text=break%20a%20leg",
            url);
    }

    [Fact]
    public void Build_YandexTranslate_WithExplicitSource_UsesPairLangParam()
    {
        var url = TranslationUrlBuilder.Build(
            TranslationEngine.YandexTranslate,
            "en",
            "ja",
            "hello world");

        Assert.Equal(
            "https://translate.yandex.com/?lang=en-ja&text=hello%20world",
            url);
    }

    [Theory]
    [InlineData("zh-tw")]
    [InlineData("ar")]
    [InlineData("hi")]
    [InlineData("tr")]
    [InlineData("uk")]
    [InlineData("sv")]
    public void LanguageCatalog_SupportsAdditionalWorldLanguages(string code)
    {
        Assert.True(LanguageCatalog.IsValidSource(code));
        Assert.True(LanguageCatalog.IsValidTarget(code));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    public void Build_EmptyOrWhitespace_ThrowsArgumentException(string text)
    {
        Assert.Throws<ArgumentException>(() =>
            TranslationUrlBuilder.Build(TranslationEngine.GoogleTranslate, "auto", "pt", text));
    }

    [Fact]
    public void NormalizeInput_PreservesInternalNewlinesButNormalizesLineEndings()
    {
        var result = TranslationUrlBuilder.NormalizeInput("  \r\nline 1\r\nline 2\r\n  ");

        Assert.Equal("line 1\nline 2", result);
    }
}
