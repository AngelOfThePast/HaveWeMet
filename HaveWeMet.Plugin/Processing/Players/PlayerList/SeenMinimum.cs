using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class SeenMinimum
{
    #region Fields

    public const int UsesDefault = 0;
    public const int NoMinimum = 1;

    #endregion

    #region Properties

    public static bool IsSuspended { get; set; }

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    public static bool IsConfigured => Config.FilterByTimesSeen && (Config.HideSeenFewerThan > NoMinimum || HasContentMinimum);

    private static bool HasContentMinimum => Config.FilterTimesSeenByContent && Config.ContentSeenMinimums.Values.Any(m => m > NoMinimum);

    public static bool AppliesToList => Config.PlayerListFilter != PlayerListFilter.PlayersByContentType && !MarkedPlayerLists.IsMarkList(Config.PlayerListFilter);

    public static bool IsActive => IsConfigured && !IsSuspended;

    public static string Key => IsActive
        ? $"{Config.HideSeenFewerThan}_{Config.FilterTimesSeenByContent}_{string.Join(',', Config.ContentSeenMinimums.Select(p => $"{p.Key}:{p.Value}"))}"
        : string.Empty;

    #endregion

    #region Answers

    public static Func<Player, bool> Keeps()
    {
        if (!IsActive || !AppliesToList)
        {
            return _ => true;
        }

        var defaultMinimum = Config.HideSeenFewerThan;
        Dictionary<DutyCategory, int> contentMinimums = Config.FilterTimesSeenByContent ? new(Config.ContentSeenMinimums) : [];
        var contentCounts = ServiceContext.PlayerCacheService.GetPlayerContentCounts();
        return player => IsKept(player, SeenCounts(player, contentCounts), contentMinimums, defaultMinimum);
    }

    private static List<(DutyCategory Category, int Count)> SeenCounts(Player listed_player, Dictionary<int, Dictionary<DutyCategory, int>> content_counts)
    {
        var counts = content_counts.GetValueOrDefault(listed_player.Id) ?? [];
        var seenCounts = counts.Select(c => (c.Key, c.Value))
                               .ToList();
        var onlyPassed = listed_player.OverworldSeenCount - counts.GetValueOrDefault(DutyCategory.Interaction);
        if (onlyPassed > 0)
        {
            seenCounts.Add((DutyCategory.ZoneVisit, onlyPassed));
        }

        return seenCounts;
    }

    private static bool IsKept(Player listed_player, List<(DutyCategory Category, int Count)> seen_counts, Dictionary<DutyCategory, int> content_minimums, int default_minimum)
    {
        if (seen_counts.Count == 0)
        {
            return default_minimum <= NoMinimum || TimesSeen.Meetings(listed_player) >= default_minimum;
        }

        var meetsContentMinimum = seen_counts.Any(c => content_minimums.TryGetValue(c.Category, out var minimum) && c.Count >= minimum);
        return meetsContentMinimum || seen_counts.Where(c => !content_minimums.ContainsKey(c.Category)).Sum(c => c.Count) >= default_minimum;
    }

    #endregion
}
