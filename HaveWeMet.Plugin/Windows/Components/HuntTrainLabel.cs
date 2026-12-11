using System;
using System.Numerics;
using Dalamud.Interface;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class HuntTrainLabel
{
    public const string Name = "Hunt Train";
    private const string Description = "A hunt train you rode, from the first mark to the last.";
    private static readonly Vector4 TrainColor = new(0.35f, 0.75f, 0.45f, 1f);
    private static readonly Lazy<Tag> TrainTag = new(() => new Tag
    {
        Type = TagType.Marker,
        Name = Name,
        Description = Description,
        IconType = TagIconType.FontAwesome,
        IconId = (uint)FontAwesomeIcon.Train,
        Color = Sheets.FindClosestUiColor(TrainColor).Id,
    });

    public static void Pill() => TagPill.DrawStatic(TrainTag.Value);

    public static float Width() => TagPill.Width(TrainTag.Value);

    public static void Heading() => DefaultTagLabel.TagHeading(TrainTag.Value);
}
