using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class TagPill
{
    #region Methods

    public static TagIconChoice Icon(Tag tag) => new(tag.IconType, tag.IconId);

    public static float Width(Tag tag, PillSize pillSize = PillSize.Normal, string? label = null) =>
        Pill.Width(label ?? tag.Name, false, Icon(tag), pillSize);

    public static void Draw(string id, Tag tag) =>
        Pill.Draw(id, tag.Name, PillStyle.FromUiColor(tag.Color), null, tag.Description, Icon(tag));

    public static void DrawStatic(Tag tag, PillSize pillSize = PillSize.Normal, string? label = null) =>
        Pill.DrawStatic(label ?? tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag), pillSize);

    public static void DrawPair(Tag tag, Tag pairedTag) =>
        Pill.DrawStatic(PairLabel(tag, pairedTag), PillStyle.FromUiColor(tag.Color), $"{tag.Description} / {pairedTag.Description}", Icon(tag), PillSize.Normal, Icon(pairedTag));

    private static string PairLabel(Tag tag, Tag pairedTag) => $"{tag.Name}/{pairedTag.Name}";

    public static bool DrawClickable(string id, Tag tag, string? label = null) =>
        Pill.DrawClickable(id, label ?? tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag));

    #endregion
}
