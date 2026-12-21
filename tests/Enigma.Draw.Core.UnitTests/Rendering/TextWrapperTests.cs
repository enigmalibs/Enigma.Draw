using System.Linq;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class TextWrapperTests
{
    // 10 units a character at this size.
    private static readonly TextStyle Style = new(FontSize: 10 / 0.6);

    private static string[] Lines(string text, double width)
        => [.. TextWrapper.Layout(text, width, Style, ApproximateTextMeasurer.Instance).Select(line => line.Text)];

    [Fact]
    public void Words_WrapGreedily() => Assert.Equal(["aaa bb", "cc dd"], Lines("aaa bb cc dd", 60));

    [Fact]
    public void LineBreaks_AreKept_AndAnEmptyParagraphIsAnEmptyLine()
        => Assert.Equal(["one", string.Empty, "two"], Lines("one\n\ntwo", 1000));

    [Fact]
    public void AWordWiderThanTheWidth_StaysWholeOnItsOwnLine()
        => Assert.Equal(["a", "verylongword", "b"], Lines("a verylongword b", 50));

    [Fact]
    public void EmptyText_HasNoLines() => Assert.Empty(Lines(string.Empty, 100));

    [Fact]
    public void EachLine_CarriesItsMetrics()
    {
        WrappedLineCheck(TextWrapper.Layout("abc", 100, Style, ApproximateTextMeasurer.Instance).Single());

        static void WrappedLineCheck(WrappedLine line) => Assert.Equal(30, line.Metrics.Width, 9);
    }
}
