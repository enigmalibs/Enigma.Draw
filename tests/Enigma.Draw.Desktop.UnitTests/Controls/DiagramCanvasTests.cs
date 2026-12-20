using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Controls;

[Collection(HeadlessCollection.Name)]
public sealed class DiagramCanvasTests(HeadlessAvaloniaFixture fixture)
{
    private static readonly GeometricShape RedBox = new() { Id = "red", X = 100, Y = 100, Width = 120, Height = 60, Color = ShapeColor.Red };

    private static uint Argb(ColorValue color) => ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;

    private static DiagramSession SessionOf(DiagramDocument document)
        => new(new DiagramEditor(document), new AvaloniaTextMeasurer());

    private static (Window Window, DiagramCanvas Canvas) Show(DiagramSession session, ThemeVariant variant)
    {
        DiagramCanvas canvas = new() { Session = session };
        Window window = new() { Content = canvas, Width = 400, Height = 300, RequestedThemeVariant = variant };
        window.Show();
        window.UpdateLayout();

        return (window, canvas);
    }

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ARedRectangle_IsFilledInTheThemesRed_OverTheThemesBackground(string variantName)
        => fixture.Run(() =>
        {
            ThemeVariant variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            DiagramTheme theme = variantName == "Dark" ? DiagramTheme.Dark : DiagramTheme.Light;
            (Window window, DiagramCanvas canvas) = Show(SessionOf(DiagramDocument.Empty with { Shapes = [RedBox] }), variant);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(theme.Resolve(ShapeColor.Red).Fill), frame.At(canvas, new Point(160, 115)));
                Assert.Equal(Argb(theme.CanvasBackground), frame.At(canvas, new Point(5, 5)));
            }

            window.Close();
        });

    [Fact]
    public void AnEdit_Repaints()
        => fixture.Run(() =>
        {
            DiagramSession session = SessionOf(DiagramDocument.Empty);
            (Window window, DiagramCanvas canvas) = Show(session, ThemeVariant.Light);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Light.CanvasBackground), frame.At(canvas, new Point(160, 115)));
            }

            session.Editor.Apply(document => document with { Shapes = [RedBox] });

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Light.Resolve(ShapeColor.Red).Fill), frame.At(canvas, new Point(160, 115)));
            }

            window.Close();
        });

    [Fact]
    public void SwitchingTheTheme_Repaints()
        => fixture.Run(() =>
        {
            (Window window, DiagramCanvas canvas) = Show(SessionOf(DiagramDocument.Empty), ThemeVariant.Light);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Light.CanvasBackground), frame.At(canvas, new Point(5, 5)));
            }

            window.RequestedThemeVariant = ThemeVariant.Dark;

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Dark.CanvasBackground), frame.At(canvas, new Point(5, 5)));
            }

            window.Close();
        });

    [Fact]
    public void TheShapesSample_LoadsAndRenders()
        => fixture.Run(() =>
        {
            string path = Path.Combine(System.AppContext.BaseDirectory, "docs", "samples", "shapes.edraw");
            DiagramDocument document = DiagramSerializer.Deserialize(File.ReadAllText(path));

            Assert.Equal(13, document.Shapes.Count);
            Assert.Contains(document.Shapes, shape => shape.Rotation == 30);
            Assert.Contains(document.Shapes, shape => shape is GeometricShape { Kind: ShapeKind.Rectangle, CornerRadius: 12 });

            DiagramCanvas canvas = new() { Session = SessionOf(document) };
            Window window = new() { Content = canvas, Width = 1000, Height = 450 };
            window.Show();
            window.UpdateLayout();

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                // The first shape, a blue rounded rectangle at (40, 40), 140 × 70; sampled clear of its text.
                Assert.Equal(Argb(DiagramTheme.Light.Resolve(ShapeColor.Blue).Fill), frame.At(canvas, new Point(60, 50)));
            }

            window.Close();
        });
}
