using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class TagPill
{
    public static TagIconChoice Icon(Tag tag) => new(tag.IconType, tag.IconId);

    public static float Width(Tag tag, bool hasAction) =>
        Pill.Width(tag.Name, hasAction, Icon(tag));

    public static bool Draw(string id, Tag tag, PillAction? action = null) =>
        Pill.Draw(id, tag.Name, PillStyle.FromUiColor(tag.Color), action, tag.Description, Icon(tag));
}
