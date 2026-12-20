using System.Collections.Generic;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class DocumentTabViewModelTests
{
    [Fact]
    public void AnUntitledTab_IsNamedByItsNumber()
    {
        DocumentTabViewModel tab = new(new DiagramSessionFactory(ApproximateTextMeasurer.Instance).Create(DiagramDocument.Empty), null, 3);

        Assert.Equal("Untitled-3", tab.Title);
        Assert.Equal("Untitled-3", tab.ToolTip);
        Assert.True(tab.IsUntitled);
    }

    [Fact]
    public void ATabWithAFile_ShowsItsNameAndPath()
    {
        DocumentTabViewModel tab = new(new DiagramSessionFactory(ApproximateTextMeasurer.Instance).Create(DiagramDocument.Empty), "/work/flow.edraw", 0);

        Assert.Equal("flow.edraw", tab.Title);
        Assert.Equal("/work/flow.edraw", tab.ToolTip);
    }

    [Fact]
    public void SettingThePath_RenamesTheTab()
    {
        DocumentTabViewModel tab = new(new DiagramSessionFactory(ApproximateTextMeasurer.Instance).Create(DiagramDocument.Empty), null, 1);
        List<string?> changed = [];
        tab.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        tab.FilePath = "/work/new.edraw";

        Assert.Equal("new.edraw", tab.Title);
        Assert.Contains(nameof(DocumentTabViewModel.Title), changed);
        Assert.Contains(nameof(DocumentTabViewModel.ToolTip), changed);
    }

    [Fact]
    public void IsDirtyAndSummary_FollowTheEditor()
    {
        DocumentTabViewModel tab = new(new DiagramSessionFactory(ApproximateTextMeasurer.Instance).Create(DiagramDocument.Empty), null, 1);
        List<string?> changed = [];
        tab.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        tab.Session.Editor.Apply(document => document with { Shapes = [new GeometricShape { Id = "a" }] });

        Assert.True(tab.IsDirty);
        Assert.Equal("1 shapes, 0 connectors", tab.Summary);
        Assert.Contains(nameof(DocumentTabViewModel.IsDirty), changed);
        Assert.Contains(nameof(DocumentTabViewModel.Summary), changed);
    }
}
