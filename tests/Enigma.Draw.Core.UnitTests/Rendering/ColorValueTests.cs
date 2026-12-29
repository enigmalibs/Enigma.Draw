using System;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class ColorValueTests
{
    [Fact]
    public void Parse_ReadsRgbAsOpaque()
    {
        ColorValue color = ColorValue.Parse("#3574F0");

        Assert.Equal(new ColorValue(255, 0x35, 0x74, 0xF0), color);
        Assert.Equal("#3574F0", color.ToHex());
    }

    [Fact]
    public void Parse_ReadsArgb_AndToHexKeepsTheAlpha()
    {
        ColorValue color = ColorValue.Parse("#803574f0");

        Assert.Equal(0x80, color.A);
        Assert.Equal("#803574F0", color.ToHex());
        Assert.Equal("#3574F0", color.ToRgbHex());
    }

    [Theory]
    [InlineData("3574F0")]
    [InlineData("#3574F")]
    [InlineData("#GGGGGG")]
    [InlineData("")]
    public void Parse_RejectsAnythingElse(string text) => Assert.Throws<FormatException>(() => ColorValue.Parse(text));
}
