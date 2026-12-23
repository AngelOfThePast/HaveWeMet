using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet;

public static class HuntTrainLabel
{
    #region Fields

    public const string Name = HuntNames.Train;
    public const uint HuntIconId = 61819;

    #endregion

    #region Properties

    private static Vector4 HuntColor { get; } = new(0.78f, 0.2f, 0.18f, 1f);
    private static Dictionary<string, Tag> Tags { get; } = [];
    private static Dictionary<string, Tag> MarkTags { get; } = [];

    #endregion

    #region Drawing

    public static void Heading(string? label = null) => DefaultTagLabel.TagHeading(TagFor(label));

    public static void Pill(string? label = null) => TagPill.DrawStatic(TagFor(label));

    public static void MarkPill(HuntTrainMark mark) => TagPill.DrawStatic(MarkTagFor(mark));

    #endregion

    #region Layout

    public static float Width(string? label = null) => TagPill.Width(TagFor(label));

    public static float MarkWidth(HuntTrainMark mark) => TagPill.Width(MarkTagFor(mark));

    #endregion

    #region Helpers

    private static Tag TagFor(string? label)
    {
        var huntName = string.IsNullOrEmpty(label) ? Name : label;
        if (!Tags.TryGetValue(huntName, out var trainTag))
        {
            trainTag = HuntTag(huntName, HuntNames.IsTrain(huntName) ? Language.HuntTrainDescription : Language.SRankDescription);
            Tags[huntName] = trainTag;
        }

        return trainTag;
    }

    private static Tag MarkTagFor(HuntTrainMark mark)
    {
        var key = $"{mark.MarkId}_{mark.TerritoryId}";
        if (!MarkTags.TryGetValue(key, out var markTag))
        {
            markTag = HuntTag(HuntMarks.Name(mark.MarkId), HuntDescriptions.Of(mark));
            MarkTags[key] = markTag;
        }

        return markTag;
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
