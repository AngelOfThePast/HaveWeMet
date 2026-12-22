using System.Text;

namespace HaveWeMet;

public static class StringExtensions
{
    #region Methods

    public static string TruncateWithEllipsis(this string full_text, int length_limit)
    {
        if (string.IsNullOrEmpty(full_text))
        {
            return string.Empty;
        }

        return full_text.Length > length_limit ? new StringBuilder(full_text, 0, length_limit, length_limit + 3).Append("...").ToString() : full_text;
    }

    public static string FirstCharToLower(this string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        return char.ToLowerInvariant(input[0]) + input[1..];
    }

    #endregion
}
