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

    public static bool IsConfigured => Config.FilterByTimesSeen &&
                                       (Config.HideSeenFewerThan > NoMinimum ||
                                        HasContentMinimum);

    private static bool HasContentMinimum => Config.FilterTimesSeenByContent &&
                                             Config.ContentSeenMinimums.Values.Any(m => m > NoMinimum);

    public static bool AppliesToList =>
        Config.PlayerListFilter != PlayerListFilter.PlayersByContentType &&
        !MarkedPlayerLists.IsMarkList(Config.PlayerListFilter);

    public static bool IsActive => IsConfigured &&
                                   !IsSuspended;

    public static string Key => IsActive
        ? $"{Config.HideSeenFewerThan}_{Config.FilterTimesSeenByContent}_{string.Join(',', Config.ContentSeenMinimums.Select(p => $"{p.Key}:{p.Value}"))}"
        : string.Empty;

    #endregion

    #region Methods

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

    private static IEnumerable<(DutyCategory Category, int Count)> SeenCounts(Player listed_player, Dictionary<int, Dictionary<DutyCategory, int>> content_counts)
    {
        var counts = content_counts.GetValueOrDefault(listed_player.Id) ?? [];
        foreach (var (category, count) in counts)
        {
            yield return (category, count);
        }

        var onlyPassed = listed_player.OverworldSeenCount - counts.GetValueOrDefault(DutyCategory.Interaction);
        if (onlyPassed > 0)
        {
            yield return (DutyCategory.ZoneVisit, onlyPassed);
        }
    }

    private static bool IsKept(Player listed_player, IEnumerable<(DutyCategory Category, int Count)> seen_counts, Dictionary<DutyCategory, int> content_minimums, int default_minimum)
    {
        var wasSeen = false;
        var countTowardDefault = 0;
        foreach (var (category, count) in seen_counts)
        {
            wasSeen = true;
            if (!content_minimums.TryGetValue(category, out var minimum))
            {
                countTowardDefault += count;
            }
            else if (count >= minimum)
            {
                return true;
            }
        }

        return wasSeen ? countTowardDefault >= default_minimum : default_minimum <= NoMinimum ||
                                                                 TimesSeen.Meetings(listed_player) >= default_minimum;
    }

    #endregion
}
