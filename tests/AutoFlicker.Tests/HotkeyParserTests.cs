using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class HotkeyParserTests
{
    [Theory]
    [InlineData("F6", 0x75, false, false, false, false)]
    [InlineData("f8", 0x77, false, false, false, false)]
    [InlineData("F24", 0x87, false, false, false, false)]
    [InlineData("Ctrl+F6", 0x75, true, false, false, false)]
    [InlineData("Strg+Shift+K", 0x4B, true, false, true, false)]
    [InlineData("Ctrl + Alt + Shift + Win + Q", 0x51, true, true, true, true)]
    [InlineData("Space", 0x20, false, false, false, false)]
    [InlineData("NumPad5", 0x65, false, false, false, false)]
    [InlineData("7", 0x37, false, false, false, false)]
    public void TryParse_ReadsModifiersAndKeys(string text, int vk, bool ctrl, bool alt, bool shift, bool win)
    {
        Assert.True(HotkeyParser.TryParse(text, out var hotkey));
        Assert.Equal(vk, hotkey.VirtualKey);
        Assert.Equal(ctrl, hotkey.Ctrl);
        Assert.Equal(alt, hotkey.Alt);
        Assert.Equal(shift, hotkey.Shift);
        Assert.Equal(win, hotkey.Win);
        Assert.True(hotkey.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("F25")]
    [InlineData("Foo")]
    [InlineData("Hyper+F6")]
    [InlineData("Ctrl+F6+Alt")]
    public void TryParse_RejectsBrokenInput(string? text)
    {
        Assert.False(HotkeyParser.TryParse(text, out var hotkey));
        Assert.False(hotkey.IsValid);
    }

    [Theory]
    [InlineData("F6")]
    [InlineData("F8")]
    [InlineData("Ctrl+Shift+K")]
    [InlineData("Ctrl+Alt+Shift+Win+F12")]
    [InlineData("Space")]
    public void Format_ParsesBackToTheSameHotkey(string text)
    {
        Assert.True(HotkeyParser.TryParse(text, out var hotkey));
        var formatted = HotkeyParser.Format(hotkey);
        Assert.True(HotkeyParser.TryParse(formatted, out var again));
        Assert.Equal(hotkey, again);
    }

    [Fact]
    public void Format_OrdersModifiersPredictably()
    {
        var hotkey = new Hotkey(0x4B, Ctrl: true, Alt: true, Shift: true, Win: false);
        Assert.Equal("Ctrl+Alt+Shift+K", HotkeyParser.Format(hotkey));
    }

    [Fact]
    public void ModifierFlags_MatchWin32Values()
    {
        var hotkey = new Hotkey(0x75, Ctrl: true, Alt: true, Shift: true, Win: true);
        Assert.Equal(0x0001u | 0x0002u | 0x0004u | 0x0008u, hotkey.Modifiers);
    }

    [Fact]
    public void InvalidHotkey_FormatsAsQuestionMark()
    {
        Assert.Equal("?", Hotkey.None.ToString());
    }
}
