using System;
using Enigma.Draw.Core.Editing;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class UndoHistoryTests
{
    [Fact]
    public void UndoAndRedo_SwapStates()
    {
        UndoHistory<string> history = new();
        history.Push("a");

        Assert.True(history.CanUndo);
        Assert.Equal("a", history.Undo("b"));
        Assert.True(history.CanRedo);
        Assert.Equal("b", history.Redo("a"));
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void Push_ClearsTheRedoStates()
    {
        UndoHistory<string> history = new();
        history.Push("a");
        history.Undo("b");

        history.Push("a");

        Assert.False(history.CanRedo);
    }

    [Fact]
    public void TheOldestState_IsDroppedPastTheCapacity()
    {
        UndoHistory<int> history = new(capacity: 2);
        history.Push(1);
        history.Push(2);
        history.Push(3);

        Assert.Equal(3, history.Undo(4));
        Assert.Equal(2, history.Undo(3));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void UndoWithNothingToUndo_Throws()
        => Assert.Throws<InvalidOperationException>(() => new UndoHistory<int>().Undo(0));
}
