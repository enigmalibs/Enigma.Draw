using System;

namespace Enigma.Draw.Core.Model;

/// <summary>
/// Makes element identifiers.
/// </summary>
public static class IdGenerator
{
    /// <summary>
    /// A new identifier: 12 lowercase hexadecimal characters.
    /// </summary>
    /// <returns>The identifier.</returns>
    public static string NewId() => Guid.NewGuid().ToString("N")[..12];
}
