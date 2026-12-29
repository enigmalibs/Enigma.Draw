using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.VisualTree;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class PaletteViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void EveryEntry_HasAThumbnailAndATooltip()
        => fixture.Run(() =>
        {
            PaletteView view = new() { DataContext = new PaletteViewModel(new ActiveSession(), new FakeIconPicker()) };
            Window window = new() { Content = view, Width = 300, Height = 900 };
            window.Show();
            window.UpdateLayout();

            Button[] buttons = [.. view.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("paletteItem"))];

            Assert.Equal(25, buttons.Length);
            Assert.Equal(24, buttons.Count(button => button.Content is ShapeThumbnail));
            Assert.Single(buttons, button => button.Name == "IconButton");
            Assert.All(buttons, button => Assert.False(string.IsNullOrEmpty(ToolTip.GetTip(button) as string)));

            window.Close();
        });

    [Fact]
    public void AThumbnail_DrawsItsShapeInTheThemesColours()
        => fixture.Run(() =>
        {
            ShapeThumbnail thumbnail = new() { Shape = Core.Editing.ShapeCatalog.Find("rectangle")!.Prototype, Width = 40, Height = 40 };
            Window window = new() { Content = thumbnail, Width = 100, Height = 100, Background = Brushes.Black };
            window.Show();
            window.UpdateLayout();

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                ColorValue fill = DiagramTheme.Light.Resolve(Core.Model.ShapeColor.Default).Fill;
                uint expected = ((uint)fill.A << 24) | ((uint)fill.R << 16) | ((uint)fill.G << 8) | fill.B;
                Assert.Equal(expected, frame.At(thumbnail, new Point(20, 20)));
            }

            window.Close();
        });

    [Fact]
    public void TheConnectors_AreTwelveThumbnails_TheArmedOneMarked()
        => fixture.Run(() =>
        {
            ActiveSession active = new()
            {
                Current = new Core.Editing.DiagramSession(new Core.Editing.DiagramEditor(Core.Model.DiagramDocument.Empty), ApproximateTextMeasurer.Instance),
            };
            PaletteView view = new() { DataContext = new PaletteViewModel(active, new FakeIconPicker()) };
            Window window = new() { Content = view, Width = 300, Height = 1400 };
            window.Show();
            window.UpdateLayout();

            Button[] buttons = [.. view.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("connectorItem"))];

            Assert.Equal(12, buttons.Length);
            Assert.All(buttons, button => Assert.IsType<ConnectorThumbnail>(button.Content));
            Assert.DoesNotContain(buttons, button => button.Classes.Contains("active"));

            active.Current.Interaction.BeginConnectorTool(Core.Model.ConnectorKind.Arrow);
            Assert.Equal(["Arrow"], buttons.Where(button => button.Classes.Contains("active")).Select(button => ToolTip.GetTip(button) as string));
            Assert.Contains("active", view.FindControl<Button>("BezierButton")!.Classes);
            Assert.DoesNotContain("active", view.FindControl<Button>("StraightButton")!.Classes);

            window.Close();
        });
}

