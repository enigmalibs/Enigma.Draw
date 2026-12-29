using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class ContextMenuTests(HeadlessAvaloniaFixture fixture)
{
    private static (MainWindow Window, MainWindowViewModel ViewModel, DiagramView View, DiagramCanvas Canvas) Open(IHost host)
    {
        MainWindow window = host.Services.GetRequiredService<MainWindow>();
        MainWindowViewModel viewModel = host.Services.GetRequiredService<MainWindowViewModel>();
        window.DataContext = viewModel;
        App.RegisterHosts(host.Services, window);
        window.Width = 1200;
        window.Height = 800;
        window.Show();
        viewModel.Workspace.NewCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        DiagramView view = window.GetVisualDescendants().OfType<DiagramView>().First(candidate => candidate.IsEffectivelyVisible);
        DiagramCanvas canvas = view.FindControl<DiagramCanvas>("Canvas")!;

        return (window, viewModel, view, canvas);
    }

    private static Core.Editing.DiagramSession SessionOf(DiagramView view) => ((DocumentTabViewModel)view.DataContext!).Session;

    private static void RightClick(Window window, Visual canvas, Point at)
    {
        Point inWindow = canvas.TranslatePoint(at, window)!.Value;
        window.MouseDown(inWindow, MouseButton.Right, RawInputModifiers.None);
        window.MouseUp(inWindow, MouseButton.Right, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public void ARightClickOnEmptyCanvas_OpensTheCanvasMenu_AndAddShapeLandsUnderThePointer()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel viewModel, DiagramView view, DiagramCanvas canvas) = Open(host);

            RightClick(window, canvas, new Point(300, 200));

            Assert.True(view.CanvasMenu.IsOpen);
            Assert.False(view.ShapeMenu.IsOpen);

            MenuItem addShape = view.CanvasMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "AddShape");
            Assert.Equal(["Standard", "Flowchart", "UML"], addShape.Items.OfType<MenuItem>().Select(item => item.Header as string));
            MenuItem rectangle = addShape.Items.OfType<MenuItem>().First().Items.OfType<MenuItem>().First();
            rectangle.Command!.Execute(null);

            Assert.Equal(SessionOf(view).Viewport.ToWorld(new(300, 200)), SessionOf(view).Editor.Document.Shapes.Single().Center);

            view.CanvasMenu.Close();
            window.Close();
        });
    }

    [Fact]
    public void TheCanvasMenu_OffersAddConnector_RightUnderAddShape_WhoseKindsArmTheConnectorTool()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel viewModel, DiagramView view, DiagramCanvas canvas) = Open(host);

            RightClick(window, canvas, new Point(300, 200));

            MenuItem[] items = [.. view.CanvasMenu.Items.OfType<MenuItem>()];
            int addShape = System.Array.FindIndex(items, item => item.Tag as string == "AddShape");
            MenuItem addConnector = items[addShape + 1];
            Assert.Equal("AddConnector", addConnector.Tag);

            MenuItem[] groups = [.. addConnector.Items.OfType<MenuItem>()];
            Assert.Equal(["Standard", "UML"], groups.Select(item => item.Header as string));
            Assert.Equal([5, 7], groups.Select(group => group.Items.Count));
            Assert.All(groups.SelectMany(group => group.Items.OfType<MenuItem>()), item => Assert.IsType<ConnectorThumbnail>(item.Icon));

            groups[1].Items.OfType<MenuItem>().Single(item => item.Header as string == "Inheritance").Command!.Execute(null);

            Assert.Equal(ConnectorKind.Inheritance, SessionOf(view).Interaction.ConnectorTool);
            Assert.Empty(SessionOf(view).Editor.Document.Connectors);

            view.CanvasMenu.Close();
            window.Close();
        });
    }

    [Fact]
    public void ARightClickOnAShape_OpensTheShapeMenu()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel viewModel, DiagramView view, DiagramCanvas canvas) = Open(host);
            viewModel.Palette.Categories[0].Items[0].AddHereCommand.Execute(null);
            Shape shape = SessionOf(view).Editor.Document.Shapes.Single();
            SessionOf(view).Editor.ClearSelection();
            Core.Geometry.Point2D centre = SessionOf(view).Viewport.ToScreen(shape.Center);

            RightClick(window, canvas, new Point(centre.X, centre.Y));

            Assert.True(view.ShapeMenu.IsOpen);
            Assert.False(view.CanvasMenu.IsOpen);
            Assert.Equal([shape.Id], SessionOf(view).Editor.Selection);
            Assert.Equal(10, view.ShapeMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "Colour").Items.Count);

            view.ShapeMenu.Close();
            window.Close();
        });
    }

    [Fact]
    public void TheShapeMenu_OffersTheConnectionPoints_EnabledOnceAConnectorMeetsTheShape()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel viewModel, DiagramView view, DiagramCanvas canvas) = Open(host);
            viewModel.Palette.Categories[0].Items[0].AddHereCommand.Execute(null);
            Core.Editing.DiagramEditor editor = SessionOf(view).Editor;
            Shape shape = editor.Document.Shapes.Single();
            Core.Geometry.Point2D centre = SessionOf(view).Viewport.ToScreen(shape.Center);

            RightClick(window, canvas, new Point(centre.X, centre.Y));

            MenuItem points = view.ShapeMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "ConnectionPoints");
            MenuItem[] entries = [.. points.Items.OfType<MenuItem>()];
            Assert.Equal(["_Distribute Evenly", "_Regroup in the Middle", "_Automatic"], entries.Select(entry => entry.Header as string));
            Assert.All(entries, entry => Assert.False(entry.Command!.CanExecute(null)));
            view.ShapeMenu.Close();

            editor.AddConnector(new Connector { Id = "c", Source = ConnectorEnd.Attached(shape.Id), Target = ConnectorEnd.Free(new Core.Geometry.Point2D(shape.X + 400, shape.Y)) });
            editor.Select([shape.Id]);
            Dispatcher.UIThread.RunJobs();

            Assert.All(entries, entry => Assert.True(entry.Command!.CanExecute(null)));
            entries[0].Command!.Execute(null);
            Assert.Equal(AnchorSide.Right, editor.Document.Connectors.Single().Source.Side);

            window.Close();
        });
    }

    [Fact]
    public void ARightClickOnAConnector_OpensTheConnectorMenu()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel viewModel, DiagramView view, DiagramCanvas canvas) = Open(host);
            Core.Editing.DiagramSession session = SessionOf(view);
            session.Editor.Apply(document => document with
            {
                Shapes = [new GeometricShape { Id = "a", X = 100, Y = 100 }, new GeometricShape { Id = "b", X = 400, Y = 100 }],
                Connectors = [new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
            });
            Core.Geometry.Point2D middle = session.Viewport.ToScreen(new Core.Geometry.Point2D(310, 130));

            RightClick(window, canvas, new Point(middle.X, middle.Y));

            Assert.True(view.ConnectorMenu.IsOpen);
            Assert.False(view.ShapeMenu.IsOpen);
            Assert.Equal(["ab"], session.Editor.Selection);
            MenuItem kind = view.ConnectorMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "Kind");
            Assert.Equal(12, kind.Items.OfType<MenuItem>().Count());
            Assert.IsType<Separator>(kind.Items[5]);
            Assert.Equal(2, view.ConnectorMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "Routing").Items.Count);
            Assert.Equal(10, view.ConnectorMenu.Items.OfType<MenuItem>().Single(item => item.Tag as string == "Colour").Items.Count);

            viewModel.Connectors.KindChoices[7].Command.Execute(null);
            Assert.Equal(ConnectorKind.Inheritance, session.Editor.Document.Connectors[0].Kind);

            view.ConnectorMenu.Close();
            window.Close();
        });
    }
}

