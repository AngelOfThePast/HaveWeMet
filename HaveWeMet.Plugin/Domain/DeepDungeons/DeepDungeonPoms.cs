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

    #region Methods

    public static string Format(IEnumerable<(byte ItemId, byte Count)> poms)
    {
        return string.Join(EntrySeparator, poms.Where(p => p.ItemId != 0 &&
                                                           p.Count != 0)
                                               .OrderBy(p => p.ItemId)
                                               .Select(p => $"{p.ItemId}{ValueSeparator}{p.Count}"));
    }

    public static bool IsCloseTo(string entered, string saved)
    {
        if (entered == saved)
        {
            return true;
        }

        var enteredCounts = Parse(entered);
        var savedCounts = Parse(saved);
        var hasNoExtras = enteredCounts.All(p => savedCounts.TryGetValue(p.Key, out var count) &&
                                                 p.Value <= count);
        return hasNoExtras &&
               savedCounts.Sum(p => p.Value - enteredCounts.GetValueOrDefault(p.Key)) <= MostUsedBeforeSnapshot;
    }

    private static Dictionary<int, int> Parse(string poms)
    {
        return poms.Split(EntrySeparator, System.StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Split(ValueSeparator))
            .ToDictionary(p => int.Parse(p[0]), p => int.Parse(p[1]));
    }

    #endregion
}
