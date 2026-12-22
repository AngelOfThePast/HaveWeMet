using System.Collections.Generic;

namespace HaveWeMet;

public static class LetterRange
{
    #region Methods

    public static string? Of(IReadOnlyList<string> sorted_names)
    {
        if (sorted_names.Count == 0)
        {
            return null;
        }

        var first = FirstLetter(sorted_names[0]);
        var last = FirstLetter(sorted_names[^1]);
        return first == last ? first : $"{first}-{last}";
    }

    private static string FirstLetter(string player_name)
    {
        return player_name.Length == 0 ? string.Empty : player_name[..1].ToUpperInvariant();
    }

    #endregion
}
