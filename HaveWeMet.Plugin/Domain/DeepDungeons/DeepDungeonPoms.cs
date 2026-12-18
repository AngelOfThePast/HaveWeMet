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
        return string.Join(EntrySeparator, poms.Where(pom => pom.ItemId != 0 && pom.Count != 0).OrderBy(pom => pom.ItemId).Select(pom => $"{pom.ItemId}{ValueSeparator}{pom.Count}"));
    }

    public static bool IsCloseTo(string entered, string saved)
    {
        if (entered == saved)
        {
            return true;
        }

        var enteredCounts = Parse(entered);
        var savedCounts = Parse(saved);
        var hasNoExtras = enteredCounts.All(pom => savedCounts.TryGetValue(pom.Key, out var count) && pom.Value <= count);
        return hasNoExtras && savedCounts.Sum(pom => pom.Value - enteredCounts.GetValueOrDefault(pom.Key)) <= MostUsedBeforeSnapshot;
    }

    private static Dictionary<int, int> Parse(string poms)
    {
        return poms.Split(EntrySeparator, System.StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split(ValueSeparator))
            .ToDictionary(parts => int.Parse(parts[0]), parts => int.Parse(parts[1]));
    }

    #endregion
}
