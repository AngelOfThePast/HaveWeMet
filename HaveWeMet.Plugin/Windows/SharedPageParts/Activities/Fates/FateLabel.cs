using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class FateLabel
{
    #region Fields

    private const uint AllFates = 0;

    #endregion

    #region Properties

    public static string AllName => Language.Fates;

    private static Vector4 FateColor { get; } = new(0.6f, 0.3f, 0.75f, 1f);
    private static Dictionary<uint, Tag> Tags { get; } = [];

    #endregion

    #region Drawing

    public static void AllHeading() => DefaultTagLabel.TagHeading(TagFor(AllFates));

    public static void AllPill() => Pill(AllFates);

    public static void Pill(uint fate_id) => TagPill.DrawStatic(TagFor(fate_id));

    #endregion

    #region Layout

    public static float AllWidth() => Width(AllFates);

    public static float Width(uint fate_id) => TagPill.Width(TagFor(fate_id));

    #endregion

    #region Answers

    public static string Name(uint fate_id)
    {
        var fateName = NotoriousMonsters.FateName(fate_id);
        return string.IsNullOrEmpty(fateName) ? DutyCategories.Name(DutyCategory.Fate) : fateName;
    }

    #endregion

    #region Helpers

    private static Tag TagFor(uint fate_id)
    {
        if (!Tags.TryGetValue(fate_id, out var fateTag))
        {
            fateTag = new Tag
            {
                Type = TagType.Marker,
                Name = fate_id == AllFates ? AllName : Name(fate_id),
                Description = fate_id == AllFates ? Language.FatesDescription : NotoriousMonsters.FateDescription(fate_id),
                IconType = TagIconType.Game,
                IconId = DutyCategories.FateIconId,
                Color = Sheets.FindClosestTextColor(FateColor).Id,
            };
            Tags[fate_id] = fateTag;
        }

        return fateTag;
    }

    #endregion
}
