using System;
using System.Text;

namespace Enigma.Draw.Core.Uml;

/// <summary>
/// A member as one line of text, the way it is typed: <c>+ {static} count: int</c>.
/// </summary>
public static class UmlMemberText
{
    private const string StaticMarker = "{static}";
    private const string AbstractMarker = "{abstract}";

    /// <summary>
    /// Reads a typed line: a leading <c>+</c>, <c>-</c>, <c>#</c> or <c>~</c> sets the visibility;
    /// <c>{static}</c> and <c>{abstract}</c> anywhere, or the leading words <c>static</c> and
    /// <c>abstract</c>, set the flags; white space collapses; the rest is the signature.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The member.</returns>
    public static UmlMember Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        string text = line.Trim();
        UmlVisibility visibility = text.Length > 0 ? VisibilityOf(text[0]) : UmlVisibility.None;

        if (visibility != UmlVisibility.None)
        {
            text = text[1..];
        }

        bool isStatic = RemoveMarker(ref text, StaticMarker);
        bool isAbstract = RemoveMarker(ref text, AbstractMarker);

        while (true)
        {
            text = text.TrimStart();

            if (RemoveLeadingWord(ref text, "static"))
            {
                isStatic = true;
            }
            else if (RemoveLeadingWord(ref text, "abstract"))
            {
                isAbstract = true;
            }
            else
            {
                break;
            }
        }

        return new UmlMember
        {
            Visibility = visibility,
            Signature = CollapseWhiteSpace(text),
            IsStatic = isStatic,
            IsAbstract = isAbstract,
        };
    }

    /// <summary>
    /// The line that <see cref="Parse"/> reads back as the same member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The symbol, the markers, the signature.</returns>
    public static string Format(UmlMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        StringBuilder text = new(Prefix(member.Visibility));

        if (member.IsStatic)
        {
            text.Append(StaticMarker).Append(' ');
        }

        if (member.IsAbstract)
        {
            text.Append(AbstractMarker).Append(' ');
        }

        return text.Append(member.Signature).ToString();
    }

    /// <summary>
    /// The text drawn for a member: its symbol and its signature; the flags are drawn as styles.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The text.</returns>
    public static string Display(UmlMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        return Prefix(member.Visibility) + member.Signature;
    }

    /// <summary>
    /// A member as an operation: unchanged when its signature has a parameter list, else with an empty
    /// one after its name — before the type when there is one (<c>count: int</c> → <c>count(): int</c>),
    /// else at the end (<c>Save</c> → <c>Save()</c>). An empty signature stays empty.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The member with a parameter list.</returns>
    public static UmlMember AsOperation(UmlMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        string signature = member.Signature;

        if (signature.Length == 0 || IsOperation(signature))
        {
            return member;
        }

        int colon = signature.IndexOf(':', StringComparison.Ordinal);

        return member with { Signature = colon < 0 ? signature + "()" : signature[..colon].TrimEnd() + "()" + signature[colon..] };
    }

    /// <summary>
    /// Whether a signature is an operation's: it has a parameter list.
    /// </summary>
    /// <param name="signature">The signature.</param>
    /// <returns><see langword="true"/> when it contains <c>(</c>.</returns>
    public static bool IsOperation(string signature)
    {
        ArgumentNullException.ThrowIfNull(signature);

        return signature.Contains('(', StringComparison.Ordinal);
    }

    /// <summary>
    /// The symbol of a visibility.
    /// </summary>
    /// <param name="visibility">The visibility.</param>
    /// <returns><c>+</c>, <c>-</c>, <c>#</c>, <c>~</c>, or empty for none.</returns>
    public static string Symbol(UmlVisibility visibility) => visibility switch
    {
        UmlVisibility.Public => "+",
        UmlVisibility.Private => "-",
        UmlVisibility.Protected => "#",
        UmlVisibility.Package => "~",
        _ => string.Empty,
    };

    private static string Prefix(UmlVisibility visibility) => visibility == UmlVisibility.None ? string.Empty : Symbol(visibility) + " ";

    private static UmlVisibility VisibilityOf(char symbol) => symbol switch
    {
        '+' => UmlVisibility.Public,
        '-' => UmlVisibility.Private,
        '#' => UmlVisibility.Protected,
        '~' => UmlVisibility.Package,
        _ => UmlVisibility.None,
    };

    private static bool RemoveMarker(ref string text, string marker)
    {
        bool found = false;
        int index;

        while ((index = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            text = string.Concat(text.AsSpan(0, index), " ", text.AsSpan(index + marker.Length));
            found = true;
        }

        return found;
    }

    private static bool RemoveLeadingWord(ref string text, string word)
    {
        if (text.StartsWith(word, StringComparison.OrdinalIgnoreCase) && (text.Length == word.Length || char.IsWhiteSpace(text[word.Length])))
        {
            text = text[word.Length..];
            return true;
        }

        return false;
    }

    private static string CollapseWhiteSpace(string text)
    {
        StringBuilder result = new(text.Length);
        bool space = false;

        foreach (char c in text.Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                space = true;
                continue;
            }

            if (space)
            {
                result.Append(' ');
                space = false;
            }

            result.Append(c);
        }

        return result.ToString();
    }
}
