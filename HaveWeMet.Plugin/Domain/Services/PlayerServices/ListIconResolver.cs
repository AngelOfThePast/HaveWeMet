using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class ListIconResolver
{
    public static List<TagIconChoice> Resolve(Player player) =>
        PlayerConfigService.GetListIcons(player)
            .Select(slot => Resolve(slot, player.EncounterTallies))
            .OfType<TagIconChoice>()
            .ToList();

    private static TagIconChoice? Resolve(ListIconSlot slot, EncounterTallies tallies) => slot.Source switch
    {
        ListIconSource.Custom when slot.CustomIcon.Type != TagIconType.None => slot.CustomIcon,
        ListIconSource.MostSeenJob => FirstVisibleJobIcon(EncounterTallies.ByMostSeen(tallies.JobsForIcons)),
        ListIconSource.RecentJob => FirstVisibleJobIcon(EncounterTallies.ByMostRecent(tallies.JobsForIcons)),
        ListIconSource.MostSeenDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostSeen(tallies.DutyTypes)),
        ListIconSource.RecentDutyType => FirstDutyTypeIcon(EncounterTallies.ByMostRecent(tallies.DutyTypes)),
        _ => null,
    };

    private static TagIconChoice? FirstVisibleJobIcon(IEnumerable<uint> jobIds) => jobIds
        .Select(jobId => ServiceContext.TagService.GetDefaultTag(TagType.Job, jobId))
        .Where(tag => tag is { IsHidden: false } && tag.IconType != TagIconType.None)
        .Select(tag => (TagIconChoice?)new TagIconChoice(tag!.IconType, tag.IconId))
        .FirstOrDefault();

    private static TagIconChoice? FirstDutyTypeIcon(IEnumerable<uint> dutyTypeIds) => dutyTypeIds
        .Select(DefaultTagCatalog.DutyTypeIcon)
        .Where(iconId => iconId != 0)
        .Select(iconId => (TagIconChoice?)new TagIconChoice(TagIconType.Game, iconId))
        .FirstOrDefault();
}
