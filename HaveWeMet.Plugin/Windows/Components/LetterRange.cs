using System.Collections.Generic;

namespace HaveWeMet.Windows.Components;

public static class LetterRange
{
    #region Methods

    public static string? Of(IReadOnlyList<string> sortedNames)
    {
        if (sortedNames.Count == 0)
        {
            return null;
        }

        var first = FirstLetter(sortedNames[0]);
        var last = FirstLetter(sortedNames[^1]);
        return first == last ? first : $"{first}-{last}";
    }

    private static string FirstLetter(string name) => name.Length == 0 ? string.Empty : name[..1].ToUpperInvariant();

    #endregion
}
