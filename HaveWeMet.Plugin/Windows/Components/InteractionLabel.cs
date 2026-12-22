using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class InteractionLabel
{
    #region Fields

    private const uint IconId = 9;
    private const string GroupName = "Group";
    private const string HeadingFormat = "{0} · {1} Interaction";
    private const string Description = "Emotes you shared.";
    private static readonly Vector4 Color = new(0.85f, 0.45f, 0.65f, 1f);
    private static readonly Dictionary<string, Tag> Tags = [];

    #endregion

    #region Methods

    public static void Heading(string time, IReadOnlyList<string> names)
    {
        DefaultTagLabel.TagHeading(TagFor(string.Format(HeadingFormat, time, names.Count == 1 ? names[0] : GroupName)));
    }

    public static void Heading(string label)
    {
        DefaultTagLabel.TagHeading(TagFor(label));
    }

    public static void Pill(string names)
    {
        TagPill.DrawStatic(TagFor(names));
    }

    public static float Width(string names)
    {
        return TagPill.Width(TagFor(names));
    }

    private static Tag TagFor(string label)
    {
        if (!Tags.TryGetValue(label, out var interactionTag))
        {
            Tags[label] = interactionTag = new Tag { Type = TagType.Marker, Name = label, Description = Description, IconType = TagIconType.Game, IconId = IconId, Color = Sheets.FindClosestTextColor(Color).Id };
        }

        return interactionTag;
    }

    #endregion
}
