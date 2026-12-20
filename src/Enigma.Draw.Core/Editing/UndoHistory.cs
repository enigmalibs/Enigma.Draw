using System;
using System.Collections.Generic;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// An undo/redo history of immutable states: undoing swaps the current state for the one before it.
/// </summary>
/// <typeparam name="T">The state type.</typeparam>
public sealed class UndoHistory<T>
{
    private readonly LinkedList<T> _past = new();
    private readonly Stack<T> _future = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UndoHistory{T}"/> class.
    /// </summary>
    /// <param name="capacity">How many past states are kept; the oldest is dropped beyond it.</param>
    public UndoHistory(int capacity = 200)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        Capacity = capacity;
    }

    /// <summary>
    /// Gets how many past states are kept.
    /// </summary>
    public int Capacity { get; }

    /// <summary>
    /// Gets a value indicating whether there is a state to undo to.
    /// </summary>
    public bool CanUndo => _past.Count > 0;

    /// <summary>
    /// Gets a value indicating whether there is a state to redo to.
    /// </summary>
    public bool CanRedo => _future.Count > 0;

    /// <summary>
    /// Records the state an edit is about to replace. Clears the redo states.
    /// </summary>
    /// <param name="previous">The state before the edit.</param>
    public void Push(T previous)
    {
        _future.Clear();
        _past.AddLast(previous);

        if (_past.Count > Capacity)
        {
            _past.RemoveFirst();
        }
    }

    /// <summary>
    /// Steps back.
    /// </summary>
    /// <param name="current">The current state, which becomes redoable.</param>
    /// <returns>The state to go back to.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to undo.</exception>
    public T Undo(T current)
    {
        if (_past.Last is not { } last)
        {
            throw new InvalidOperationException("There is nothing to undo.");
        }

        _past.RemoveLast();
        _future.Push(current);

        return last.Value;
    }

    /// <summary>
    /// Steps forward again.
    /// </summary>
    /// <param name="current">The current state, which becomes undoable.</param>
    /// <returns>The state to go forward to.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to redo.</exception>
    public T Redo(T current)
    {
        if (_future.Count == 0)
        {
            throw new InvalidOperationException("There is nothing to redo.");
        }

        _past.AddLast(current);

        return _future.Pop();
    }

    /// <summary>
    /// Forgets every state.
    /// </summary>
    public void Clear()
    {
        _past.Clear();
        _future.Clear();
    }
}
