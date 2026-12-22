using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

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

    public static void Pill(uint fate_id)
    {
        TagPill.DrawStatic(TagFor(fate_id));
    }

    public static float Width(uint fate_id)
    {
        return TagPill.Width(TagFor(fate_id));
    }

    public static void AllPill()
    {
        Pill(AllFates);
    }

    public static float AllWidth()
    {
        return Width(AllFates);
    }

    public static void AllHeading()
    {
        DefaultTagLabel.TagHeading(TagFor(AllFates));
    }

    public static string Name(uint fate_id)
    {
        return NotoriousMonsters.FateName(fate_id) is { Length: > 0 } fateName ? fateName : DutyCategories.Name(DutyCategory.Fate);
    }

    private static Tag TagFor(uint fate_id)
    {
        if (Tags.TryGetValue(fate_id, out var fateTag))
        {
            return fateTag;
        }

        fateTag = new Tag
        {
            Type = TagType.Marker,
            Name = fate_id == AllFates ? AllName : Name(fate_id),
            Description = fate_id == AllFates ? AllDescription : NotoriousMonsters.FateDescription(fate_id),
            IconType = TagIconType.Game,
            IconId = DutyCategories.FateIconId,
            Color = Sheets.FindClosestTextColor(FateColor).Id,
        };
        Tags[fate_id] = fateTag;
        return fateTag;
    }

    #endregion
}
