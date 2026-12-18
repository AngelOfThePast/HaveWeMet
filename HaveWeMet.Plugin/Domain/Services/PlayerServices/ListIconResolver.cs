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

    public static List<ListIcon> Resolve(Player player)
    {
        return PlayerConfigService.GetListIcons(player)
            .Select(slot => Resolve(slot, player.EncounterTallies))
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
        .Select(jobId => ServiceContext.TagService.GetDefaultTag(TagType.Job, jobId))
        .Where(tag => tag is { IsHidden: false } && tag.IconType != TagIconType.None)
        .Select(tag => (ListIcon?)new ListIcon(new TagIconChoice(tag!.IconType, tag.IconId), Explained(reason, tag.Name)))
        .FirstOrDefault();
    }

    private static ListIcon? FirstDutyTypeIcon(IEnumerable<uint> duty_type_ids, string reason)
    {
        return duty_type_ids
        .Select(dutyTypeId => (DutyTypeId: dutyTypeId, IconId: DefaultTagCatalog.DutyTypeIcon(dutyTypeId)))
        .Where(dutyType => dutyType.IconId != 0)
        .Select(dutyType => (ListIcon?)new ListIcon(new TagIconChoice(TagIconType.Game, dutyType.IconId), Explained(reason, DefaultTagCatalog.DutyTypeName(dutyType.DutyTypeId))))
        .FirstOrDefault();
    }

    private static string Explained(string reason, string name)
    {
        return $"{reason}: {name}";
    }

    #endregion
}
