using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class ListIconResolver
{
    #region Answers

    public static List<ListIcon> Resolve(Player listed_player)
    {
        return PlayerConfigService.GetListIcons(listed_player).Select(s => Resolve(s, listed_player))
                                                              .OfType<ListIcon>()
                                                              .ToList();
    }

    private static ListIcon? Resolve(ListIconSlot slot, Player listed_player)
    {
        var tallies = listed_player.EncounterTallies;
        return ListedSource(slot.Source) switch
        {
            ListIconSource.Custom when slot.CustomIcon.Type != TagIconType.None => new ListIcon(slot.CustomIcon, Language.CustomIconReason),
            ListIconSource.MostSeenJob => FirstVisibleJobIcon(EncounterTallies.ByMostSeen(tallies.JobsForIcons, RunGroups.ClassRepeats(listed_player)), Language.MostSeenJobReason),
            ListIconSource.RecentJob => FirstVisibleJobIcon(EncounterTallies.ByMostRecent(tallies.JobsForIcons), Language.LastSeenJobReason),
            ListIconSource.MostSeenDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostSeen(tallies.DutyTypes, RunGroups.DutyTypeRepeats(listed_player)), Language.MostSeenDutyTypeReason),
            ListIconSource.RecentDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostRecent(tallies.DutyTypes), Language.LastSeenDutyTypeReason),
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

        return (config.PlayerListFilter, source) switch
        {
            (PlayerListFilter.RecentPlayers, ListIconSource.MostSeenJob) => ListIconSource.RecentJob,
            (PlayerListFilter.RecentPlayers, ListIconSource.MostSeenDutyType) => ListIconSource.RecentDutyType,
            (PlayerListFilter.MostSeenPlayers, ListIconSource.RecentJob) => ListIconSource.MostSeenJob,
            (PlayerListFilter.MostSeenPlayers, ListIconSource.RecentDutyType) => ListIconSource.MostSeenDutyType,
            _ => source,
        };
    }

    private static ListIcon? FirstVisibleJobIcon(IEnumerable<uint> job_ids, string reason)
    {
        return job_ids.Select(j => ServiceContext.TagService.GetDefaultTag(TagType.Job, j))
                      .Where(t => t != null && !t.IsHidden && t.IconType != TagIconType.None)
                      .Select(t => (ListIcon?)new ListIcon(new TagIconChoice(t!.IconType, t.IconId), string.Format(Language.ListIconReason, reason, t.Name)))
                      .FirstOrDefault();
    }

    private static ListIcon? FirstDutyTypeIcon(IEnumerable<uint> duty_type_ids, string reason)
    {
        return duty_type_ids.Select(d => (DutyTypeId: d, IconId: DefaultTagCatalog.DutyTypeIcon(d)))
                            .Where(d => d.IconId != 0)
                            .Select(d => (ListIcon?)new ListIcon(new TagIconChoice(TagIconType.Game, d.IconId), string.Format(Language.ListIconReason, reason, DefaultTagCatalog.DutyTypeName(d.DutyTypeId))))
                            .FirstOrDefault();
    }

    #endregion
}
