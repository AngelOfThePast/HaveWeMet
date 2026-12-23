using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class DeepDungeonPoms
{
    #region Fields

    public const int MostUsedBeforeSnapshot = 2;
    private const char EntrySeparator = ',';
    private const char ValueSeparator = ':';

    #endregion

    #region Answers

    public static string Format(IEnumerable<(byte ItemId, byte Count)> poms)
    {
        return string.Join(EntrySeparator, poms.Where(p => p.ItemId != 0 && p.Count != 0)
                                               .OrderBy(p => p.ItemId)
                                               .Select(p => $"{p.ItemId}{ValueSeparator}{p.Count}"));
    }

    public static bool IsCloseTo(string entered, string saved)
    {
        var enteredCounts = Parse(entered);
        var savedCounts = Parse(saved);
        var hasNoExtras = enteredCounts.All(p => p.Value <= savedCounts.GetValueOrDefault(p.Key));
        return hasNoExtras && savedCounts.Sum(p => p.Value - enteredCounts.GetValueOrDefault(p.Key)) <= MostUsedBeforeSnapshot;
    }

    private static Dictionary<int, int> Parse(string poms)
    {
        return poms.Split(EntrySeparator, StringSplitOptions.RemoveEmptyEntries).Select(e => e.Split(ValueSeparator))
                                                                                .ToDictionary(p => int.Parse(p[0]), p => int.Parse(p[1]));
    }

    #endregion
}
