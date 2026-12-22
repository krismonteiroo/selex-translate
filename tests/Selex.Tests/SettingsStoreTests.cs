using Selex.Core;

namespace Selex.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public SettingsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"selex-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var store = new SettingsStore(_settingsPath);

        var settings = store.Load();

        Assert.Equal(TranslationEngine.GoogleTranslate, settings.Engine);
        Assert.Equal("auto", settings.SourceLanguage);
        Assert.Equal("pt", settings.TargetLanguage);
        Assert.Equal("Alt+Z", settings.Hotkey);
        Assert.Equal(360, settings.PopupWidth);
        Assert.Equal(240, settings.PopupHeight);
        Assert.Equal(75, settings.PopupZoomPercent);
        Assert.True(settings.AutoScrollToAnswer);
        Assert.Equal(0, settings.AutoScrollOffsetPx);
        Assert.True(settings.CloseOnClickOutside);
        Assert.True(settings.CloseOnEscape);
        Assert.False(settings.StartWithWindows);
    }

    [Fact]
    public void Normalize_ClampsOutOfRangeValuesAndFixesInvalidFields()
    {
        var raw = new SelexSettings
        {
            SourceLanguage = "zz-invalid",
            TargetLanguage = "not-a-lang",
            Hotkey = "Z",
            PopupWidth = 9999,
            PopupHeight = 10,
            PopupZoomPercent = 300,
            AutoScrollOffsetPx = 9999,
        };

        var normalized = raw.Normalize();

        Assert.Equal("auto", normalized.SourceLanguage);
        Assert.Equal("pt", normalized.TargetLanguage);
        Assert.Equal("Alt+Z", normalized.Hotkey);
        Assert.Equal(SelexSettings.MaxPopupWidth, normalized.PopupWidth);
        Assert.Equal(SelexSettings.MinPopupHeight, normalized.PopupHeight);
        Assert.Equal(SelexSettings.MaxZoomPercent, normalized.PopupZoomPercent);
        Assert.Equal(SelexSettings.MaxScrollOffsetPx, normalized.AutoScrollOffsetPx);
    }

    [Fact]
    public void Normalize_ClampsBelowMinimumWidthAndZoom()
    {
        var raw = new SelexSettings
        {
            PopupWidth = 50,
            PopupHeight = 5000,
            PopupZoomPercent = 5,
            AutoScrollOffsetPx = -9999,
            TargetLanguage = "auto", // target cannot be auto-detect
        };

        var normalized = raw.Normalize();

        Assert.Equal(SelexSettings.MinPopupWidth, normalized.PopupWidth);
        Assert.Equal(SelexSettings.MaxPopupHeight, normalized.PopupHeight);
        Assert.Equal(SelexSettings.MinZoomPercent, normalized.PopupZoomPercent);
        Assert.Equal(SelexSettings.MinScrollOffsetPx, normalized.AutoScrollOffsetPx);
        Assert.Equal("pt", normalized.TargetLanguage);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAtomicallyWithoutTempFileLeftBehind()
    {
        var store = new SettingsStore(_settingsPath);
        var settings = new SelexSettings
        {
            Engine = TranslationEngine.DeepL,
            SourceLanguage = "en",
            TargetLanguage = "es",
            Hotkey = "Ctrl+Shift+T",
            PopupWidth = 420,
            PopupHeight = 300,
            PopupZoomPercent = 100,
            AutoScrollToAnswer = false,
            AutoScrollOffsetPx = 120,
            CloseOnClickOutside = false,
            CloseOnEscape = true,
            StartWithWindows = true,
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(settings, loaded);
        Assert.True(File.Exists(_settingsPath));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.tmp"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    [InlineData("null")]
    public void Load_WhenFileCorruptOrEmpty_FallsBackToDefaultsWithoutThrowing(string content)
    {
        File.WriteAllText(_settingsPath, content);
        var store = new SettingsStore(_settingsPath);

        var loaded = store.Load();

        Assert.Equal(SelexSettings.CreateDefault(), loaded);
    }

    [Fact]
    public void Save_NormalizesBeforeWriting()
    {
        var store = new SettingsStore(_settingsPath);
        store.Save(new SelexSettings { PopupWidth = 5000, Hotkey = "invalid" });

        var loaded = store.Load();

        Assert.Equal(SelexSettings.MaxPopupWidth, loaded.PopupWidth);
        Assert.Equal("Alt+Z", loaded.Hotkey);
    }

    [Fact]
    public void SaveAndLoad_PreservesYandexProviderAndNonPortugueseTarget()
    {
        var store = new SettingsStore(_settingsPath);
        var settings = new SelexSettings
        {
            Engine = TranslationEngine.YandexTranslate,
            SourceLanguage = "ja",
            TargetLanguage = "en",
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(TranslationEngine.YandexTranslate, loaded.Engine);
        Assert.Equal("ja", loaded.SourceLanguage);
        Assert.Equal("en", loaded.TargetLanguage);
    }
}
