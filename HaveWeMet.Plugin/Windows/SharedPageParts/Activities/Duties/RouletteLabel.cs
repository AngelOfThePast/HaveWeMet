using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class RouletteLabel
{
    #region Fields

    public const uint IconId = 61807;
    public const string QueuedTogetherText = "You queued for this roulette together.";
    private const string NameFormat = "{0} Roulette";
    private const string DescriptionFormat = "You got this duty from Duty Roulette: {0}.";
    private static readonly Vector4 RouletteColor = new(0.2f, 0.45f, 0.75f, 1f);
    private static readonly Dictionary<uint, Tag> Tags = [];

    #endregion

    #region Methods

    public static void UnderHeading(uint? roulette_id)
    {
        if (roulette_id is not { } rouletteId ||
            Roulettes.Name(rouletteId) is not { } rouletteName)
        {
            return;
        }

        if (!Tags.TryGetValue(rouletteId, out var rouletteTag))
        {
            Tags[rouletteId] = rouletteTag = CreateTag(rouletteName);
        }

        var left = ImGui.GetCursorPosX();
        var pillWidth = TagPill.Width(rouletteTag);
        var centered = left + Math.Max(0f, (ScrollCanvas.VisibleWidth() - left - pillWidth) / 2f);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(centered, pillWidth));
        ScrollCanvas.RequireFrom(left, pillWidth);
        TagPill.DrawStatic(rouletteTag);
    }

    private static Tag CreateTag(string roulette_name)
    {
        return new()
        {
            Type = TagType.Marker,
            Name = string.Format(NameFormat, roulette_name),
            Description = string.Format(DescriptionFormat, roulette_name),
            IconType = TagIconType.Game,
            IconId = IconId,
            Color = Sheets.FindClosestTextColor(RouletteColor).Id,
        };
    }

    #endregion
}
