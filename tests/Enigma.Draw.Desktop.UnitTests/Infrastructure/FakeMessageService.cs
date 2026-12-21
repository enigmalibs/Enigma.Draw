using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Records the errors that would have been shown.
/// </summary>
internal sealed class FakeMessageService : IMessageService
{
    public List<(string Title, string Message)> Errors { get; } = [];

    public Task ShowErrorAsync(string title, string message)
    {
        Errors.Add((title, message));
        return Task.CompletedTask;
    }
}
