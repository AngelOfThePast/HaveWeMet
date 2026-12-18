using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class FarmPartyLabel
{
    #region Fields

    private const string TagTooltipFormat = "{0}\nBack to back runs with the same group.";

    #endregion

    #region Methods

    public static string Title(FarmParty farm, string dutyName) => Label(farm, dutyName, farm.Name);

    public static void Pill(FarmParty farm, string dutyName) =>
        Draw(farm, dutyName, farm.Name, PillSize.Normal);

    public static void PillWithCount(FarmParty farm, string dutyName, int runCount) =>
        Draw(farm, dutyName, farm.NameWithCount(runCount), PillSize.Normal);

    public static float WidthWithCount(FarmParty farm, string dutyName, int runCount)
    {
        var label = Label(farm, dutyName, farm.NameWithCount(runCount));
        return DutyTag(farm) is { } tag
            ? Components.Pill.Width(label, false, TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag))
            : DefaultTagLabel.TextWidth(label);
    }

    public static void NamePill(FarmParty farm, int runCount)
    {
        var name = farm.NameWithCount(runCount);
        if (DutyTag(farm) is { } tag)
        {
            Components.Pill.DrawStatic(name, PillStyle.FromUiColor(tag.Color), string.Format(TagTooltipFormat, tag.Description).Trim(), TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag));
        }
        else
        {
            DefaultTagLabel.Text(name);
        }
    }

    public static float NameWidth(FarmParty farm, int runCount)
    {
        var name = farm.NameWithCount(runCount);
        return DutyTag(farm) is { } tag
            ? Components.Pill.Width(name, false, TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag))
            : DefaultTagLabel.TextWidth(name);
    }

    public static void Heading(FarmParty farm, string dutyName)
    {
        var title = Title(farm, dutyName);
        var width = DutyTag(farm) is { } tag
            ? Components.Pill.Width(title, false, TagPill.Icon(tag), PillSize.Heading, TagPill.Icon(tag))
            : PanelText.HeadingWidth(title);
        DefaultTagLabel.CenterHeading(width);
        Draw(farm, dutyName, farm.Name, PillSize.Heading);
    }

    private static void Draw(FarmParty farm, string dutyName, string name, PillSize size)
    {
        var label = Label(farm, dutyName, name);
        if (DutyTag(farm) is { } tag)
        {
            Components.Pill.DrawStatic(label, PillStyle.FromUiColor(tag.Color), string.Format(TagTooltipFormat, tag.Description).Trim(), TagPill.Icon(tag), size, TagPill.Icon(tag));
        }
        else if (size == PillSize.Heading)
        {
            PanelText.Heading(label);
        }
        else
        {
            DefaultTagLabel.Text(label);
        }
    }

    private static string Label(FarmParty farm, string dutyName, string name) => $"{name} - {DutyTag(farm)?.Name ?? dutyName}";

    private static Tag? DutyTag(FarmParty farm) =>
        ServiceContext.TagService.GetDefaultTag(TagType.Duty, farm.TerritoryId) is { IsHidden: false } tag ? tag : null;

    #endregion
}
