using System.Collections.Generic;
using System.Numerics;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class HuntTrainLabel
{
    public const string Name = HuntNames.Train;
    public const uint HuntIconId = 61819;
    private const string TrainDescription = "A hunt train you rode, from the first mark to the last.";
    private const string SRankDescription = "An S rank you fought, with everyone around it.";
    private static readonly Vector4 HuntColor = new(0.78f, 0.2f, 0.18f, 1f);
    private static readonly Dictionary<string, Tag> Tags = [];

    public static void Pill(string? label = null) => TagPill.DrawStatic(TagFor(label));

    public static float Width(string? label = null) => TagPill.Width(TagFor(label));

    public static void Heading(string? label = null) => DefaultTagLabel.TagHeading(TagFor(label));

    private static Tag TagFor(string? label)
    {
        var name = string.IsNullOrEmpty(label) ? Name : label;
        if (Tags.TryGetValue(name, out var tag))
            return tag;

        var isTrain = HuntNames.IsTrain(name);
        tag = new Tag
        {
            Type = TagType.Marker,
            Name = name,
            Description = isTrain ? TrainDescription : SRankDescription,
            IconType = TagIconType.Game,
            IconId = HuntIconId,
            Color = Sheets.FindClosestUiColor(HuntColor).Id,
        };
        Tags[name] = tag;
        return tag;
    }
}
