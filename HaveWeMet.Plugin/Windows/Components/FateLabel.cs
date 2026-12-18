using System.Collections.Generic;
using System.Numerics;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class FateLabel
{
    #region Fields

    public const string AllName = "FATEs";
    private const uint AllFates = 0;
    private const string AllDescription = "FATEs you did in the overworld. They stay together until 2 hours pass without one.";
    private static readonly Vector4 FateColor = new(0.6f, 0.3f, 0.75f, 1f);
    private static readonly Dictionary<uint, Tag> Tags = [];

    #endregion

    #region Methods

    public static void Pill(uint fateId) => TagPill.DrawStatic(TagFor(fateId));

    public static float Width(uint fateId) => TagPill.Width(TagFor(fateId));

    public static void AllPill() => Pill(AllFates);

    public static float AllWidth() => Width(AllFates);

    public static void AllHeading() => DefaultTagLabel.TagHeading(TagFor(AllFates));

    public static string Name(uint fateId) => NotoriousMonsters.FateName(fateId) is { Length: > 0 } name ? name : DutyCategories.Name(DutyCategory.Fate);

    private static Tag TagFor(uint fateId)
    {
        if (Tags.TryGetValue(fateId, out var tag))
        {
            return tag;
        }

        tag = new Tag
        {
            Type = TagType.Marker,
            Name = fateId == AllFates ? AllName : Name(fateId),
            Description = fateId == AllFates ? AllDescription : NotoriousMonsters.FateDescription(fateId),
            IconType = TagIconType.Game,
            IconId = DutyCategories.FateIconId,
            Color = Sheets.FindClosestUiColor(FateColor).Id,
        };
        Tags[fateId] = tag;
        return tag;
    }

    #endregion
}
