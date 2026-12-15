using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class PlayerListHiding
{
    private const int NoMinimum = 1;

    public static bool IsSuspended { get; set; }

    public static bool IsConfigured
    {
        get
        {
            var config = ServiceContext.ConfigService.GetConfig();
            return config.HiddenSeenOnlyCategories.Count > 0 || config.HideSeenFewerThan > NoMinimum;
        }
    }

    public static bool IsActive => IsConfigured && !IsSuspended;

    public static string Key
    {
        get
        {
            if (!IsActive)
                return string.Empty;

            var config = ServiceContext.ConfigService.GetConfig();
            return $"{config.HideSeenFewerThan}_{string.Join(',', config.HiddenSeenOnlyCategories)}";
        }
    }

    public static Func<Player, bool> Keeps()
    {
        if (!IsActive)
            return _ => true;

        var config = ServiceContext.ConfigService.GetConfig();
        var minimum = config.HideSeenFewerThan;
        var hiddenCategories = config.HiddenSeenOnlyCategories.ToHashSet();
        var seenIn = ServiceContext.PlayerCacheService.GetPlayerContentCategories();
        return player => player.SeenCount >= minimum && !IsSeenOnlyIn(player, seenIn.GetValueOrDefault(player.Id), hiddenCategories);
    }

    private static bool IsSeenOnlyIn(Player player, HashSet<DutyCategory>? seenIn, HashSet<DutyCategory> hiddenCategories)
    {
        if (hiddenCategories.Count == 0)
            return false;

        var seenInOverworld = player.OverworldSeenCount > 0;
        if (seenIn == null && !seenInOverworld)
            return false;

        if (seenInOverworld && !hiddenCategories.Contains(DutyCategory.ZoneVisit))
            return false;

        return seenIn == null || seenIn.IsSubsetOf(hiddenCategories);
    }
}
