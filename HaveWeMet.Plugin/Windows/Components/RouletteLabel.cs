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
        if (roulette_id is not { } id ||
            Roulettes.Name(id) is not { } name)
        {
            return;
        }

        if (!Tags.TryGetValue(id, out var tag))
        {
            Tags[id] = tag = CreateTag(name);
        }

        var left = ImGui.GetCursorPosX();
        var width = TagPill.Width(tag);
        var centered = left + Math.Max(0f, (ScrollCanvas.VisibleWidth() - left - width) / 2f);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(centered, width));
        ScrollCanvas.RequireFrom(left, width);
        TagPill.DrawStatic(tag);
    }

    private static Tag CreateTag(string name)
    {
        return new()
        {
            Type = TagType.Marker,
            Name = string.Format(NameFormat, name),
            Description = string.Format(DescriptionFormat, name),
            IconType = TagIconType.Game,
            IconId = IconId,
            Color = Sheets.FindClosestUiColor(RouletteColor).Id,
        };
    }

    #endregion
}
