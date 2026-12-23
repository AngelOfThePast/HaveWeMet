using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class InteractionLabel
{
    #region Fields

    private const uint IconId = 9;

    #endregion

    #region Properties

    private static Vector4 Color { get; } = new(0.85f, 0.45f, 0.65f, 1f);
    private static Dictionary<string, Tag> Tags { get; } = [];

    #endregion

    #region Drawing

    public static void Heading(string time, IReadOnlyList<string> names)
    {
        DefaultTagLabel.TagHeading(TagFor(string.Format(Language.InteractionTitle, time, names.Count == 1 ? names[0] : Language.SeveralPlayers)));
    }

    public static void Heading(string label) => DefaultTagLabel.TagHeading(TagFor(label));

    public static void Pill(string names) => TagPill.DrawStatic(TagFor(names));

    #endregion

    #region Layout

    public static float Width(string names) => TagPill.Width(TagFor(names));

    #endregion

    #region Helpers

    private static Tag TagFor(string label)
    {
        if (!Tags.TryGetValue(label, out var interactionTag))
        {
            interactionTag = new Tag
            {
                Type = TagType.Marker,
                Name = label,
                Description = Language.InteractionDescription,
                IconType = TagIconType.Game,
                IconId = IconId,
                Color = Sheets.FindClosestTextColor(Color).Id,
            };
            Tags[label] = interactionTag;
        }

        return interactionTag;
    }

    #endregion
}
