using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Keeps what is logged.
/// </summary>
/// <typeparam name="T">The class that logs.</typeparam>
internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
        => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => Entries.Add((logLevel, formatter(state, exception), exception));
}
