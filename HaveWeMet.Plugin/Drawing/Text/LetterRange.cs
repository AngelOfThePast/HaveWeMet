using System.Collections.Generic;

namespace HaveWeMet;

public static class LetterRange
{
    #region Answers

    public static string? Of(IReadOnlyList<string> sorted_names)
    {
        if (sorted_names.Count == 0)
        {
            return null;
        }

        var firstLetter = FirstLetter(sorted_names[0]);
        var lastLetter = FirstLetter(sorted_names[^1]);
        return firstLetter == lastLetter ? firstLetter : $"{firstLetter}-{lastLetter}";
    }

    private static string FirstLetter(string player_name)
    {
        return player_name.Length == 0 ? string.Empty : player_name[..1].ToUpperInvariant();
    }

    #endregion
}
