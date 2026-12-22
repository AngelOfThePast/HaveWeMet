
namespace HaveWeMet;

public static class TagPill
{
    #region Methods

    public static TagIconChoice Icon(Tag tag)
    {
        return new(tag.IconType, tag.IconId);
    }

    public static float Width(Tag tag, PillSize pill_size = PillSize.Normal, string? label = null)
    {
        return Pill.Width(label ?? tag.Name, false, Icon(tag), pill_size);
    }

    public static void Draw(string control_id, Tag tag)
    {
        Pill.Draw(control_id, tag.Name, PillStyle.FromUiColor(tag.Color), null, tag.Description, Icon(tag));
    }

    public static void DrawStatic(Tag tag, PillSize pill_size = PillSize.Normal, string? label = null)
    {
        Pill.DrawStatic(label ?? tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag), pill_size);
    }

    public static void DrawPair(Tag tag, Tag paired_tag)
    {
        Pill.DrawStatic(PairLabel(tag, paired_tag), PillStyle.FromUiColor(tag.Color), $"{tag.Description} / {paired_tag.Description}", Icon(tag), PillSize.Normal, Icon(paired_tag));
    }

    private static string PairLabel(Tag tag, Tag paired_tag)
    {
        return $"{tag.Name}/{paired_tag.Name}";
    }

    public static bool DrawClickable(string control_id, Tag tag, string? label = null)
    {
        return Pill.DrawClickable(control_id, label ?? tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag));
    }

    #endregion
}
