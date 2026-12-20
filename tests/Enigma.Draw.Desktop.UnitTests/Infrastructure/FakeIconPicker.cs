using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// An icon picker that answers with a set choice and records what it was asked.
/// </summary>
internal sealed class FakeIconPicker : IIconPicker
{
    public IconChoice? Answer { get; set; }

    public List<IconChoice?> Asked { get; } = [];

    public Task<IconChoice?> PickAsync(IconChoice? current)
    {
        Asked.Add(current);

        return Task.FromResult(Answer);
    }
}
