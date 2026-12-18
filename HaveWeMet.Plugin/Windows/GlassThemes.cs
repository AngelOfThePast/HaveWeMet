using System;
using System.Linq;
using Glasswork;

namespace HaveWeMet;

public static class GlassThemes
{
    #region Fields

    private const string LightSuffix = "-light";
    private const char NameSeparator = '-';
    public static readonly string[] Families = Look.BuiltInNames
        .ToArray()
        .Where(n => !n.EndsWith(LightSuffix, StringComparison.Ordinal))
        .ToArray();
    public static readonly string[] FamilyLabels = Families.Select(ToLabel)
                                                           .ToArray();

    #endregion

    #region Methods

    public static string NameOf(string family, bool is_light)
    {
        return is_light ? family + LightSuffix : family;
    }

    public static int IndexOf(string family)
    {
        return Math.Max(0, Array.IndexOf(Families, family));
    }

    private static string ToLabel(string family)
    {
        return string.Join(' ', family.Split(NameSeparator).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }

    #endregion
}
