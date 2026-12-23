namespace HaveWeMet;

public static class TagPill
{
    #region Drawing

    public static void Draw(string control_id, Tag shown_tag)
    {
        Pill.Draw(control_id, shown_tag.Name, PillStyle.FromUiColor(shown_tag.Color), null, shown_tag.Description, Icon(shown_tag));
    }

    public static void DrawStatic(Tag shown_tag, PillSize pill_size = PillSize.Normal, string? label = null)
    {
        Pill.DrawStatic(label ?? shown_tag.Name, PillStyle.FromUiColor(shown_tag.Color), shown_tag.Description, Icon(shown_tag), pill_size);
    }

    public static void DrawPair(Tag shown_tag, Tag paired_tag)
    {
        Pill.DrawStatic($"{shown_tag.Name}/{paired_tag.Name}", PillStyle.FromUiColor(shown_tag.Color), $"{shown_tag.Description} / {paired_tag.Description}", Icon(shown_tag), PillSize.Normal, Icon(paired_tag));
    }

    public static bool DrawClickable(string control_id, Tag shown_tag, string? label = null)
    {
        return Pill.DrawClickable(control_id, label ?? shown_tag.Name, PillStyle.FromUiColor(shown_tag.Color), shown_tag.Description, Icon(shown_tag));
    }

    #endregion

    #region Layout

    public static float Width(Tag shown_tag, PillSize pill_size = PillSize.Normal, string? label = null)
    {
        return Pill.Width(label ?? shown_tag.Name, false, Icon(shown_tag), pill_size);
    }

    #endregion

    #region Answers

    public static TagIconChoice Icon(Tag shown_tag) => new(shown_tag.IconType, shown_tag.IconId);

    #endregion
}
