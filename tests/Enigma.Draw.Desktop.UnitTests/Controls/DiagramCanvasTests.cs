using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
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
    public void AtZoom2_AShapeAtTheOrigin_IsDrawnTwiceAsLarge()
        => fixture.Run(() =>
        {
            GeometricShape box = new() { Id = "box", X = 0, Y = 0, Width = 120, Height = 60, Color = ShapeColor.Red };
            DiagramSession session = SessionOf(DiagramDocument.Empty with { Shapes = [box] });
            (Window window, DiagramCanvas canvas) = Show(session, ThemeVariant.Light);
            canvas.ShowGrid = false;

            session.Viewport.ZoomAt(default, 2);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                uint red = Argb(DiagramTheme.Light.Resolve(ShapeColor.Red).Fill);
                uint background = Argb(DiagramTheme.Light.CanvasBackground);

                // World (0, 0)–(120, 60) covers screen (0, 0)–(240, 120); its text is centred near (120, 60).
                Assert.Equal(red, frame.At(canvas, new Point(220, 110)));
                Assert.Equal(background, frame.At(canvas, new Point(250, 130)));
            }

            window.Close();
        });

    [Fact]
    public void TheCanvas_SizesItsViewport()
        => fixture.Run(() =>
        {
            DiagramSession session = SessionOf(DiagramDocument.Empty);
            (Window window, DiagramCanvas _) = Show(session, ThemeVariant.Light);

            Assert.Equal(new Size2D(400, 300), session.Viewport.Size);

            window.Close();
        });

    [Fact]
    public void TheGrid_IsDrawnAtWorldMultiplesOf20()
        => fixture.Run(() =>
        {
            (Window window, DiagramCanvas canvas) = Show(SessionOf(DiagramDocument.Empty), ThemeVariant.Light);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.NotEqual(Argb(DiagramTheme.Light.CanvasBackground), frame.At(canvas, new Point(100, 100)));
                Assert.Equal(Argb(DiagramTheme.Light.CanvasBackground), frame.At(canvas, new Point(110, 110)));
            }

            canvas.ShowGrid = false;

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Light.CanvasBackground), frame.At(canvas, new Point(100, 100)));
            }

            window.Close();
        });

    [Theory]
    [InlineData(1, 20)]
    [InlineData(0.5, 20)]
    [InlineData(0.4, 40)]
    [InlineData(0.1, 160)]
    public void TheGridSpacing_DoublesUntilDotsAre10PixelsApart(double zoom, double spacing)
        => Assert.Equal(spacing, DiagramCanvas.GridSpacingAt(zoom));

    [Fact]
    public void TheShapesSample_LoadsAndRenders()
        => fixture.Run(() =>
        {
            string path = Path.Combine(System.AppContext.BaseDirectory, "docs", "samples", "shapes.edraw");
            DiagramDocument document = DiagramSerializer.Deserialize(File.ReadAllText(path));

            Assert.Equal(15, document.Shapes.Count);
            Assert.Equal(2, document.Shapes.Count(shape => shape is IconShape));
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

    [Fact]
    public void ASelectedPinnedShape_DrawsItsPinBadge()
        => fixture.Run(() =>
        {
            DiagramSession session = SessionOf(DiagramDocument.Empty with { Shapes = [RedBox with { Pinned = true }] });
            (Window window, DiagramCanvas canvas) = Show(session, ThemeVariant.Light);
            canvas.ShowGrid = false;
            uint background = Argb(DiagramTheme.Light.CanvasBackground);

            int BadgePixels()
            {
                using RenderedFrame frame = RenderedFrame.Capture(window);
                int count = 0;

                // The badge sits just outside the box's top-right corner, (220, 100).
                for (int x = 222; x < 222 + (int)DiagramCanvas.PinBadgeSize; x++)
                {
                    for (int y = 100 - 2 - (int)DiagramCanvas.PinBadgeSize; y < 98; y++)
                    {
                        count += frame.At(canvas, new Point(x, y)) != background ? 1 : 0;
                    }
                }

                return count;
            }

            Assert.Equal(0, BadgePixels());

            session.Editor.Select(["red"]);
            Dispatcher.UIThread.RunJobs();

            Assert.True(BadgePixels() > 10);

            window.Close();
        });

    [Fact]
    public void TheConnectorsSample_LoadsAndDrawsItsLines()
        => fixture.Run(() =>
        {
            string path = Path.Combine(System.AppContext.BaseDirectory, "docs", "samples", "connectors.edraw");
            DiagramDocument document = DiagramSerializer.Deserialize(File.ReadAllText(path));

            Assert.Equal(14, document.Connectors.Count);
            Assert.Equal(12, document.Connectors.Select(connector => connector.Kind).Distinct().Count());
            Assert.All(document.Connectors, connector => Assert.True(Core.Connectors.ConnectorGeometry.TryRoute(connector, document, out _)));

            DiagramCanvas canvas = new() { Session = SessionOf(document), ShowGrid = false };
            Window window = new() { Content = canvas, Width = 1200, Height = 900 };
            window.Show();
            window.UpdateLayout();
            uint background = Argb(DiagramTheme.Light.CanvasBackground);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                // A quarter of the way along the straight arrow from (520, 65) to (640, 135): nothing but the line is there.
                int drawn = 0;

                for (int x = 548; x <= 552; x++)
                {
                    for (int y = 80; y <= 85; y++)
                    {
                        drawn += frame.At(canvas, new Point(x, y)) != background ? 1 : 0;
                    }
                }

                Assert.True(drawn > 0);
            }

            window.Close();
        });

    [Fact]
    public void TheUmlSample_OpensClean_WithItsFourClassifiers()
        => fixture.Run(() =>
        {
            string path = Path.Combine(System.AppContext.BaseDirectory, "docs", "samples", "uml-class.edraw");
            DiagramDocument document = DiagramSerializer.Deserialize(File.ReadAllText(path));
            DiagramEditor editor = new(document, measurer: new AvaloniaTextMeasurer());

            Assert.Equal(4, editor.Document.Shapes.OfType<UmlClassifierShape>().Count());
            Assert.Equal(4, editor.Document.Connectors.Count);
            Assert.False(editor.IsDirty);
            Assert.All(
                editor.Document.Shapes.OfType<UmlClassifierShape>(),
                shape => Assert.Equal(Core.Uml.UmlClassifierLayout.Compute(shape, new AvaloniaTextMeasurer()).MinSize.Height, shape.Height));

            DiagramCanvas canvas = new() { Session = new DiagramSession(editor, new AvaloniaTextMeasurer()), ShowGrid = false };
            Window window = new() { Content = canvas, Width = 1000, Height = 600 };
            window.Show();
            window.UpdateLayout();

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                // Inside the enumeration's box, left of its text: its fill.
                ColorValue fill = DiagramTheme.Light.Resolve(ShapeColor.Yellow).Fill;
                Assert.Equal(Argb(fill), frame.At(canvas, new Point(703, 150)));
            }

            window.Close();
        });
    [Fact]
    public void AShapeBeingPlaced_IsDrawnHalfTransparent_UnderThePointer_WithoutBeingAdded()
        => fixture.Run(() =>
        {
            DiagramSession session = SessionOf(DiagramDocument.Empty);
            (Window window, DiagramCanvas canvas) = Show(session, ThemeVariant.Light);
            ColorValue background = DiagramTheme.Light.CanvasBackground;
            ColorValue fill = DiagramTheme.Light.Resolve(ShapeColor.Red).Fill;

            session.Interaction.BeginPlacement(RedBox with { Id = string.Empty });
            session.Interaction.OnPointerMoved(new Core.Interaction.PointerInput(new Point2D(160, 130)));

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                uint pixel = frame.At(canvas, new Point(160, 115));
                Assert.InRange((int)((pixel >> 16) & 0xFF), Half(background.R, fill.R) - 3, Half(background.R, fill.R) + 3);
                Assert.InRange((int)((pixel >> 8) & 0xFF), Half(background.G, fill.G) - 3, Half(background.G, fill.G) + 3);
                Assert.InRange((int)(pixel & 0xFF), Half(background.B, fill.B) - 3, Half(background.B, fill.B) + 3);
                Assert.Equal(Argb(background), frame.At(canvas, new Point(300, 250)));
            }

            Assert.Empty(session.Editor.Document.Shapes);

            session.Interaction.OnPointerExited();

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(background), frame.At(canvas, new Point(160, 115)));
            }

            window.Close();
        });

    [Fact]
    public void SwitchingTheSession_EndsThePlacementOfTheOneLeft()
        => fixture.Run(() =>
        {
            DiagramSession first = SessionOf(DiagramDocument.Empty);
            (Window window, DiagramCanvas canvas) = Show(first, ThemeVariant.Light);
            first.Interaction.BeginPlacement(RedBox);

            canvas.Session = SessionOf(DiagramDocument.Empty);

            Assert.False(first.Interaction.IsToolArmed);
            window.Close();
        });

    [Fact]
    public void TheConnectionHandlesSetting_ReachesTheControllerOfEverySessionShown()
        => fixture.Run(() =>
        {
            DiagramSession first = SessionOf(DiagramDocument.Empty);
            (Window window, DiagramCanvas canvas) = Show(first, ThemeVariant.Light);
            Assert.True(first.Interaction.ConnectionHandlesEnabled);

            canvas.ShowConnectionHandles = false;
            Assert.False(first.Interaction.ConnectionHandlesEnabled);

            DiagramSession second = SessionOf(DiagramDocument.Empty);
            canvas.Session = second;
            Assert.False(second.Interaction.ConnectionHandlesEnabled);

            canvas.ShowConnectionHandles = true;
            Assert.True(second.Interaction.ConnectionHandlesEnabled);

            window.Close();
        });

    [Fact]
    public void ASelectedConnector_TurnsTheAccentColour_WithNoLineBesideIt()
        => fixture.Run(() =>
        {
            // At zoom 2 the 1.5 px line at world y = 65 covers screen rows 128.5–131.5.
            DiagramSession session = SessionOf(DiagramDocument.Empty with
            {
                Shapes = [new GeometricShape { Id = "a", X = 0, Y = 50, Width = 40, Height = 30 }, new GeometricShape { Id = "b", X = 150, Y = 50, Width = 40, Height = 30 }],
                Connectors = [new Connector { Id = "c", Kind = ConnectorKind.Line, Routing = ConnectorRouting.Straight, Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
            });
            (Window window, DiagramCanvas canvas) = Show(session, ThemeVariant.Light);
            canvas.ShowGrid = false;
            session.Viewport.ZoomAt(default, 2);
            uint background = Argb(DiagramTheme.Light.CanvasBackground);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                Assert.Equal(Argb(DiagramTheme.Light.ConnectorStroke), frame.At(canvas, new Point(190, 129)));
            }

            session.Editor.Select(["c"]);

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                uint accent = Argb(DiagramTheme.Light.Accent);
                Assert.Equal(accent, frame.At(canvas, new Point(190, 129)));
                Assert.Equal(accent, frame.At(canvas, new Point(190, 130)));
                Assert.Equal(background, frame.At(canvas, new Point(190, 127)));
                Assert.Equal(background, frame.At(canvas, new Point(190, 132)));
            }

            window.Close();
        });

    private static int Half(byte from, byte to) => (int)System.Math.Round(from + ((to - from) * DiagramCanvas.GhostOpacity));
}

