using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class ActiveSessionTests
{
    private static DiagramSession NewSession() => new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);

    [Fact]
    public void StateChanged_RelaysTheCurrentSessionsEditsAndViewport()
    {
        ActiveSession active = new();
        DiagramSession session = NewSession();
        active.Current = session;
        int states = 0;
        active.StateChanged += (_, _) => states++;

        session.Editor.Apply(document => document with { Shapes = [new GeometricShape { Id = "a" }] });
        session.Viewport.PanBy(5, 5);

        Assert.Equal(2, states);
    }

    [Fact]
    public void APreviousSession_IsNoLongerRelayed()
    {
        ActiveSession active = new();
        DiagramSession first = NewSession();
        active.Current = first;
        active.Current = NewSession();
        int states = 0;
        active.StateChanged += (_, _) => states++;

        first.Viewport.PanBy(5, 5);

        Assert.Equal(0, states);
    }

    [Fact]
    public void ChangingTheSession_RaisesBothEvents_OnceEach()
    {
        ActiveSession active = new();
        int current = 0;
        int states = 0;
        active.CurrentChanged += (_, _) => current++;
        active.StateChanged += (_, _) => states++;
        DiagramSession session = NewSession();

        active.Current = session;
        active.Current = session;

        Assert.Equal(1, current);
        Assert.Equal(1, states);
    }

    [Fact]
    public void TheWorkspace_SetsTheActiveTabsSession()
    {
        using Infrastructure.WorkspaceHarness harness = new();

        harness.Workspace.NewCommand.Execute(null);
        Assert.Same(harness.Workspace.ActiveTab!.Session, harness.Active.Current);

        harness.Workspace.CloseTabCommand.Execute(null);
        Assert.Null(harness.Active.Current);
    }

    [Fact]
    public void BehindAnotherPage_ThereIsNoCurrentSession_AndItComesBack()
    {
        DiagramSession session = NewSession();
        ActiveSession active = new() { Current = session };
        int current = 0;
        int states = 0;
        active.CurrentChanged += (_, _) => current++;
        active.StateChanged += (_, _) => states++;

        active.IsShown = false;
        Assert.Null(active.Current);
        Assert.Equal((1, 1), (current, states));

        // Nobody sees it.
        session.Viewport.PanBy(5, 5);
        Assert.Equal((1, 1), (current, states));

        active.IsShown = true;
        Assert.Same(session, active.Current);
        Assert.Equal((2, 2), (current, states));
    }

    [Fact]
    public void ATabChangedBehindAnotherPage_IsTheCurrentOneOnceShown()
    {
        ActiveSession active = new() { Current = NewSession(), IsShown = false };
        int current = 0;
        active.CurrentChanged += (_, _) => current++;
        DiagramSession second = NewSession();

        active.Current = second;
        Assert.Null(active.Current);
        Assert.Equal(0, current);

        active.IsShown = true;
        Assert.Same(second, active.Current);
        Assert.Equal(1, current);
    }

    [Fact]
    public void CommitPendingInput_RunsTheCommitter_AndNothingWithoutOne()
    {
        ActiveSession active = new();
        int commits = 0;

        active.CommitPendingInput();
        active.PendingInputCommitter = () => commits++;
        active.CommitPendingInput();

        Assert.Equal(1, commits);
    }
}
