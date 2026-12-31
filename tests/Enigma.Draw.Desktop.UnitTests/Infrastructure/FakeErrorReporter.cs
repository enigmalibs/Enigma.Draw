using System;
using System.Collections.Concurrent;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Records the errors that would have been reported, from whatever thread they come.
/// </summary>
internal sealed class FakeErrorReporter : IErrorReporter
{
    public ConcurrentQueue<(Exception Exception, string Source)> Reports { get; } = [];

    public void Report(Exception exception, string source) => Reports.Enqueue((exception, source));
}
