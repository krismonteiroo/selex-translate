using Selex.Core;

namespace Selex.Tests;

public sealed class AutoScrollScriptTests
{
    [Fact]
    public void Build_WhenDisabled_ReturnsEmptyString()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.GoogleTranslate,
            "pt",
            enabled: false);

        Assert.Equal(string.Empty, script);
    }

    [Fact]
    public void Build_GoogleTranslate_ContainsSafeTargetLanguageAndScrollIntoView()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.GoogleTranslate,
            "pt-pt",
            enabled: true);

        Assert.Contains("scrollIntoView", script);
        Assert.Contains("MutationObserver", script);
        Assert.Contains("4000", script);
        Assert.Contains("\"pt-PT\"", script);
        Assert.DoesNotContain("c-wiz", script);
        // Must stay non-destructive: never hides or removes branding/DOM nodes.
        Assert.DoesNotContain(".remove(", script);
        Assert.DoesNotContain("display = \"none\"", script);
        Assert.DoesNotContain("display='none'", script);
    }

    [Fact]
    public void Build_DeepL_TargetsOutputContainerSafely()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.DeepL,
            "pt",
            enabled: true);

        Assert.Contains("scrollIntoView", script);
        Assert.Contains("MutationObserver", script);
        Assert.Contains("\"pt-BR\"", script);
        Assert.Contains("[lang^=\"", script);
        Assert.DoesNotContain(".remove(", script);
    }

    [Fact]
    public void Build_YandexTranslate_TargetsOutputContainerSafely()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.YandexTranslate,
            "pt",
            enabled: true);

        Assert.Contains("scrollIntoView", script);
        Assert.Contains("MutationObserver", script);
        Assert.Contains("\"pt\"", script);
        Assert.DoesNotContain(".remove(", script);
    }

    [Fact]
    public void Build_WithScrollOffset_AppliesRequestedPixelAdjustment()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.GoogleTranslate,
            "pt",
            enabled: true,
            scrollOffsetPx: 80);

        Assert.Contains("const userOffset = 80;", script);
        Assert.Contains("window.scrollBy({ top: userOffset", script);
    }

    [Fact]
    public void Build_WithNegativeScrollOffset_AppliesNegativeAdjustment()
    {
        var script = AutoScrollScript.Build(
            TranslationEngine.GoogleTranslate,
            "pt",
            enabled: true,
            scrollOffsetPx: -60);

        Assert.Contains("const userOffset = -60;", script);
    }

    [Fact]
    public void BuildEscapeListener_PostsCloseMessageOnEscape()
    {
        var script = AutoScrollScript.BuildEscapeListener();

        Assert.Contains("Escape", script);
        Assert.Contains("chrome.webview.postMessage", script);
        Assert.Contains("close", script);
    }

    [Fact]
    public void BuildScrollNow_WhenDisabled_ScrollsBackToTop()
    {
        var script = AutoScrollScript.BuildScrollNow(
            TranslationEngine.GoogleTranslate,
            "pt",
            enabled: false,
            scrollOffsetPx: 80);

        Assert.Contains("window.scrollTo", script);
        Assert.Contains("top: 0", script);
    }

    [Fact]
    public void BuildScrollNow_WhenEnabled_ScrollsImmediatelyWithOffset()
    {
        var script = AutoScrollScript.BuildScrollNow(
            TranslationEngine.GoogleTranslate,
            "pt",
            enabled: true,
            scrollOffsetPx: 60);

        Assert.Contains("scrollIntoView", script);
        Assert.Contains("const userOffset = 60;", script);
        Assert.DoesNotContain("MutationObserver", script);
    }
}
