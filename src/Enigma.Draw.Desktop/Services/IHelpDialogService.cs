using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Shows the keyboard and mouse reference.
/// </summary>
public interface IHelpDialogService
{
    /// <summary>
    /// Shows the reference, and waits until it is closed.
    /// </summary>
    /// <returns>A task that completes when the reference has closed.</returns>
    Task ShowAsync();
}
