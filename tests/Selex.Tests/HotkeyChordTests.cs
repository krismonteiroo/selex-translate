using Selex.Core;

namespace Selex.Tests;

public sealed class HotkeyChordTests
{
    [Fact]
    public void Default_IsAltZ()
    {
        var chord = HotkeyChord.Default;

        Assert.Equal(KeyModifiers.Alt, chord.Modifiers);
        Assert.Equal(0x5A, chord.KeyCode); // 'Z'
        Assert.True(chord.IsValid);
        Assert.Equal("Alt + Z", chord.ToDisplayString());
    }

    [Fact]
    public void BareNonFunctionKey_IsInvalid()
    {
        var chord = new HotkeyChord(KeyModifiers.None, 0x5A); // 'Z'

        Assert.False(chord.IsValid);
    }

    [Fact]
    public void BareSpaceKey_IsInvalid()
    {
        var chord = new HotkeyChord(KeyModifiers.None, 0x20); // Space

        Assert.False(chord.IsValid);
    }

    [Theory]
    [InlineData(0x70)] // F1
    [InlineData(0x78)] // F9
    [InlineData(0x7B)] // F12
    public void BareFunctionKeyF1ToF12_IsValid(int keyCode)
    {
        var chord = new HotkeyChord(KeyModifiers.None, keyCode);

        Assert.True(chord.IsValid);
    }

    [Theory]
    [InlineData(0x10)] // Shift
    [InlineData(0x11)] // Ctrl
    [InlineData(0x12)] // Alt
    [InlineData(0x5B)] // LWin
    [InlineData(0x5C)] // RWin
    [InlineData(0x00)] // None
    public void ModifierOnlyOrZeroKey_IsInvalidEvenWithModifiers(int keyCode)
    {
        var chord = new HotkeyChord(KeyModifiers.Ctrl | KeyModifiers.Alt, keyCode);

        Assert.False(chord.IsValid);
    }

    [Fact]
    public void DisplayString_OrdersModifiersDeterministically()
    {
        var chord = new HotkeyChord(
            KeyModifiers.Shift | KeyModifiers.Win | KeyModifiers.Alt | KeyModifiers.Ctrl,
            0x54); // 'T'

        Assert.Equal("Ctrl + Alt + Shift + Win + T", chord.ToDisplayString());
        Assert.Equal("Ctrl+Alt+Shift+Win+T", chord.ToString());
    }

    [Theory]
    [InlineData("Alt+Z", KeyModifiers.Alt, 0x5A)]
    [InlineData("Ctrl + Shift + T", KeyModifiers.Ctrl | KeyModifiers.Shift, 0x54)]
    [InlineData("win+alt+9", KeyModifiers.Win | KeyModifiers.Alt, 0x39)]
    [InlineData("F9", KeyModifiers.None, 0x78)]
    [InlineData("Ctrl+Space", KeyModifiers.Ctrl, 0x20)]
    public void TryParse_ValidChords_RoundTrip(string raw, KeyModifiers expectedMods, int expectedKey)
    {
        Assert.True(HotkeyChord.TryParse(raw, out var chord));
        Assert.Equal(expectedMods, chord.Modifiers);
        Assert.Equal(expectedKey, chord.KeyCode);
        Assert.True(HotkeyChord.TryParse(chord.ToString(), out var reparsed));
        Assert.Equal(chord, reparsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Z")]
    [InlineData("Ctrl+")]
    [InlineData("Alt+UnknownKey")]
    [InlineData("SuperDuper+Z")]
    [InlineData("Ctrl+Alt")]
    public void TryParse_InvalidChords_ReturnsFalse(string raw)
    {
        Assert.False(HotkeyChord.TryParse(raw, out _));
    }

    [Fact]
    public void ToWin32Modifiers_MapsExpectedFlagsWithNoRepeat()
    {
        var chord = new HotkeyChord(
            KeyModifiers.Alt | KeyModifiers.Ctrl | KeyModifiers.Shift | KeyModifiers.Win,
            0x5A);

        const uint ModAlt = 0x0001;
        const uint ModControl = 0x0002;
        const uint ModShift = 0x0004;
        const uint ModWin = 0x0008;
        const uint ModNoRepeat = 0x4000;

        Assert.Equal(
            ModAlt | ModControl | ModShift | ModWin | ModNoRepeat,
            chord.ToWin32Modifiers());
    }
}
