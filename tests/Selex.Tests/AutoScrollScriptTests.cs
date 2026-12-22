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
        Assert.Contains("1200", script);
        Assert.Contains("\"pt-PT\"", script);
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
        Assert.Contains("\"pt-br\"", script);
        Assert.DoesNotContain(".remove(", script);
    }

    [Fact]
    public void BuildEscapeListener_PostsCloseMessageOnEscape()
    {
        var script = AutoScrollScript.BuildEscapeListener();

        Assert.Contains("Escape", script);
        Assert.Contains("chrome.webview.postMessage", script);
        Assert.Contains("close", script);
    }
}
