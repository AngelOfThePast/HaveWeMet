using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class TagPill
{
    public static TagIconChoice Icon(Tag tag) => new(tag.IconType, tag.IconId);

    public static float Width(Tag tag, PillSize pillSize = PillSize.Normal) =>
        Pill.Width(tag.Name, false, Icon(tag), pillSize);

    public static void Draw(string id, Tag tag) =>
        Pill.Draw(id, tag.Name, PillStyle.FromUiColor(tag.Color), null, tag.Description, Icon(tag));

    public static void DrawStatic(Tag tag, PillSize pillSize = PillSize.Normal) =>
        Pill.DrawStatic(tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag), pillSize);

    public static bool DrawClickable(string id, Tag tag, string? label = null) =>
        Pill.DrawClickable(id, label ?? tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag));
}
