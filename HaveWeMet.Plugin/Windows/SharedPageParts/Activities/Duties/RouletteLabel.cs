using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class RouletteLabel
{
    #region Fields

    public const uint IconId = 61807;

    #endregion

    #region Properties

    private static Vector4 RouletteColor { get; } = new(0.2f, 0.45f, 0.75f, 1f);
    private static Dictionary<string, Tag> Tags { get; } = [];

    #endregion

    #region Drawing

    public static void UnderHeading(uint? roulette_id)
    {
        var rouletteName = roulette_id == null ? null : Roulettes.Name(roulette_id.Value);
        if (rouletteName == null)
        {
            return;
        }

        if (!Tags.TryGetValue(rouletteName, out var rouletteTag))
        {
            rouletteTag = CreateTag(rouletteName);
            Tags[rouletteName] = rouletteTag;
        }

        DefaultTagLabel.CenterHeading(TagPill.Width(rouletteTag));
        TagPill.DrawStatic(rouletteTag);
    }

    private static Tag CreateTag(string roulette_name)
    {
        return new()
        {
            Type = TagType.Marker,
            Name = string.Format(Language.RouletteName, roulette_name),
            Description = string.Format(Language.RouletteDescription, roulette_name),
            IconType = TagIconType.Game,
            IconId = IconId,
            Color = Sheets.FindClosestTextColor(RouletteColor).Id,
        };
    }

    #endregion
}
