using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class InteractionLabel
{
    private const uint IconId = 9;
    private const string GroupName = "Group";
    private const string HeadingFormat = "{0} \u00b7 {1} Interaction";
    private const string Description = "Emotes you shared.";
    private static readonly Vector4 Color = new(0.85f, 0.45f, 0.65f, 1f);
    private static readonly Dictionary<string, Tag> Headings = [];

    public static void Heading(string time, IReadOnlyList<string> names)
    {
        var heading = string.Format(HeadingFormat, time, names.Count == 1 ? names[0] : GroupName);
        if (!Headings.TryGetValue(heading, out var tag))
            Headings[heading] = tag = new Tag { Type = TagType.Marker, Name = heading, Description = Description, IconType = TagIconType.Game, IconId = IconId, Color = Sheets.FindClosestUiColor(Color).Id };

        DefaultTagLabel.TagHeading(tag);
    }

    public static float Width(string names) => DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(names);

    public static void Draw(string names)
    {
        var size = DefaultTagLabel.RowHeight;
        Helper.DrawGameIcon(IconId, ImGui.GetCursorScreenPos(), size);
        ImGui.Dummy(new Vector2(size, size));
        ImGui.SameLine();
        DefaultTagLabel.Text(names);
    }
}
