using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class ListIconResolver
{
    #region Fields

    private const string CustomReason = "Custom icon";
    private const string MostSeenJobReason = "Most seen job";
    private const string RecentJobReason = "Last seen job";
    private const string MostSeenDutyTypeReason = "Most seen duty type";
    private const string RecentDutyTypeReason = "Last seen duty type";

    #endregion

    #region Methods

    public static List<ListIcon> Resolve(Player listed_player)
    {
        return PlayerConfigService.GetListIcons(listed_player)
            .Select(s => Resolve(s, listed_player.EncounterTallies))
            .OfType<ListIcon>()
            .ToList();
    }

    private static ListIcon? Resolve(ListIconSlot slot, EncounterTallies tallies)
    {
        return ListedSource(slot.Source) switch
        {
            ListIconSource.Custom when slot.CustomIcon.Type != TagIconType.None => new ListIcon(slot.CustomIcon, CustomReason),
            ListIconSource.MostSeenJob => FirstVisibleJobIcon(EncounterTallies.ByMostSeen(tallies.JobsForIcons), MostSeenJobReason),
            ListIconSource.RecentJob => FirstVisibleJobIcon(EncounterTallies.ByMostRecent(tallies.JobsForIcons), RecentJobReason),
            ListIconSource.MostSeenDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostSeen(tallies.DutyTypes), MostSeenDutyTypeReason),
            ListIconSource.RecentDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostRecent(tallies.DutyTypes), RecentDutyTypeReason),
            _ => null,
        };
    }

    private static ListIconSource ListedSource(ListIconSource source)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.MatchIconsToSeenLists)
        {
            return source;
        }

        return config.PlayerListFilter switch
        {
            PlayerListFilter.RecentPlayers => source switch
            {
                ListIconSource.MostSeenJob => ListIconSource.RecentJob,
                ListIconSource.MostSeenDutyType => ListIconSource.RecentDutyType,
                _ => source,
            },
            PlayerListFilter.MostSeenPlayers => source switch
            {
                ListIconSource.RecentJob => ListIconSource.MostSeenJob,
                ListIconSource.RecentDutyType => ListIconSource.MostSeenDutyType,
                _ => source,
            },
            _ => source,
        };
    }

    private static ListIcon? FirstVisibleJobIcon(IEnumerable<uint> job_ids, string reason)
    {
        return job_ids
        .Select(j => ServiceContext.TagService.GetDefaultTag(TagType.Job, j))
        .Where(t => t is { IsHidden: false } &&
                    t.IconType != TagIconType.None)
        .Select(t => (ListIcon?)new ListIcon(new TagIconChoice(t!.IconType, t.IconId), Explained(reason, t.Name)))
        .FirstOrDefault();
    }

    private static ListIcon? FirstDutyTypeIcon(IEnumerable<uint> duty_type_ids, string reason)
    {
        return duty_type_ids
        .Select(d => (DutyTypeId: d, IconId: DefaultTagCatalog.DutyTypeIcon(d)))
        .Where(d => d.IconId != 0)
        .Select(d => (ListIcon?)new ListIcon(new TagIconChoice(TagIconType.Game, d.IconId), Explained(reason, DefaultTagCatalog.DutyTypeName(d.DutyTypeId))))
        .FirstOrDefault();
    }

    private static string Explained(string reason, string icon_name)
    {
        return $"{reason}: {icon_name}";
    }

    #endregion
}
