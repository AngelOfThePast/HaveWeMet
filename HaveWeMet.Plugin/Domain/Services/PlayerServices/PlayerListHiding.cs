using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class PlayerListHiding
{
    private const int NoMinimum = 1;

    public static bool IsSuspended { get; set; }

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    public static bool IsConfigured =>
        Config.HideSeenFewerThan > NoMinimum || Config.ContentListFilters.Values.Any(filter => filter.HideSeenOnlyHere || filter.SeenMinimum > NoMinimum);

    public static bool IsActive => IsConfigured && !IsSuspended;

    public static string Key => IsActive
        ? $"{Config.HideSeenFewerThan}_{string.Join(',', Config.ContentListFilters.Select(pair => $"{pair.Key}:{pair.Value.HideSeenOnlyHere}:{pair.Value.SeenMinimum}"))}"
        : string.Empty;

    public static Func<Player, bool> Keeps()
    {
        if (!IsActive || Config.PlayerListFilter == PlayerListFilter.PlayersByContentType)
            return _ => true;

        var defaultMinimum = Config.HideSeenFewerThan;
        var filters = new Dictionary<DutyCategory, ContentListFilter>(Config.ContentListFilters);
        var contentCounts = ServiceContext.PlayerCacheService.GetPlayerContentCounts();
        return player => IsKept(player, SeenCounts(player, contentCounts), filters, defaultMinimum);
    }

    private static IEnumerable<(DutyCategory Category, int Count)> SeenCounts(Player player, Dictionary<int, Dictionary<DutyCategory, int>> contentCounts)
    {
        if (contentCounts.TryGetValue(player.Id, out var counts))
            foreach (var (category, count) in counts)
                yield return (category, count);

        if (player.OverworldSeenCount > 0)
            yield return (DutyCategory.ZoneVisit, player.OverworldSeenCount);
    }

    private static bool IsKept(Player player, IEnumerable<(DutyCategory Category, int Count)> seenCounts, Dictionary<DutyCategory, ContentListFilter> filters, int defaultMinimum)
    {
        var wasSeen = false;
        var countTowardDefault = 0;
        foreach (var (category, count) in seenCounts)
        {
            wasSeen = true;
            var filter = filters.GetValueOrDefault(category);
            if (filter is { HideSeenOnlyHere: true })
                continue;

            if (filter?.SeenMinimum is not { } minimum)
                countTowardDefault += count;
            else if (count >= minimum)
                return true;
        }

        return wasSeen ? countTowardDefault >= defaultMinimum : defaultMinimum <= NoMinimum || player.SeenCount >= defaultMinimum;
    }
}
