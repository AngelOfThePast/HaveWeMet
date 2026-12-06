using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class TagPill
{
    public static TagIconChoice Icon(Tag tag) => new(tag.IconType, tag.IconId);

    public static float Width(Tag tag) =>
        Pill.Width(tag.Name, false, Icon(tag));

    public static void Draw(string id, Tag tag) =>
        Pill.Draw(id, tag.Name, PillStyle.FromUiColor(tag.Color), null, tag.Description, Icon(tag));

    public static bool DrawClickable(string id, Tag tag) =>
        Pill.DrawClickable(id, tag.Name, PillStyle.FromUiColor(tag.Color), tag.Description, Icon(tag));
}
