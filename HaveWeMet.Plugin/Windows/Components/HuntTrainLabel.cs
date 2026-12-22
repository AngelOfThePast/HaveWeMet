using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class HuntTrainLabel
{
    #region Fields

    public const string Name = HuntNames.Train;
    public const uint HuntIconId = 61819;
    private const string TrainDescription = "A hunt train you rode, from the first mark to the last.";
    private const string SRankDescription = "An S rank you fought, with everyone around it.";
    private static readonly Vector4 HuntColor = new(0.78f, 0.2f, 0.18f, 1f);
    private static readonly Dictionary<string, Tag> Tags = [];
    private static readonly Dictionary<string, Tag> MarkTags = [];

    #endregion

    #region Methods

    public static void Pill(string? label = null)
    {
        TagPill.DrawStatic(TagFor(label));
    }

    public static float Width(string? label = null)
    {
        return TagPill.Width(TagFor(label));
    }

    public static void Heading(string? label = null)
    {
        DefaultTagLabel.TagHeading(TagFor(label));
    }

    public static void MarkPill(HuntTrainMark mark)
    {
        TagPill.DrawStatic(MarkTagFor(mark));
    }

    public static float MarkWidth(HuntTrainMark mark)
    {
        return TagPill.Width(MarkTagFor(mark));
    }

    private static Tag MarkTagFor(HuntTrainMark mark)
    {
        var key = $"{mark.MarkId}_{mark.TerritoryId}";
        if (MarkTags.TryGetValue(key, out var markTag))
        {
            return markTag;
        }

        markTag = HuntTag(HuntMarks.Name(mark.MarkId), HuntDescriptions.Of(mark));
        MarkTags[key] = markTag;
        return markTag;
    }

    private static Tag TagFor(string? label)
    {
        var huntName = string.IsNullOrEmpty(label) ? Name : label;
        if (Tags.TryGetValue(huntName, out var trainTag))
        {
            return trainTag;
        }

        trainTag = HuntTag(huntName, HuntNames.IsTrain(huntName) ? TrainDescription : SRankDescription);
        Tags[huntName] = trainTag;
        return trainTag;
    }

    private static Tag HuntTag(string hunt_name, string description)
    {
        return new()
        {
            Type = TagType.Marker,
            Name = hunt_name,
            Description = description,
            IconType = TagIconType.Game,
            IconId = HuntIconId,
            Color = Sheets.FindClosestTextColor(HuntColor).Id,
        };
    }

    #endregion
}
