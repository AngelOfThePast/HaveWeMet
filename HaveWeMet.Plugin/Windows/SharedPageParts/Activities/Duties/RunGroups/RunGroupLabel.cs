using System.Linq;

namespace HaveWeMet;

public static class RunGroupLabel
{
    #region Fields

    private const string TagTooltipFormat = "{0}\nBack to back runs with the same group.";

    #endregion

    #region Methods

    public static string Title(RunGroup run_group, string duty_name) => Label(run_group, duty_name, run_group.Name);

    public static string DutyNames(RunGroup run_group)
    {
        return string.Join(' ', run_group.Runs.Select(r => PlayerViewMapper.DutyName(r.TerritoryId))
                                              .Distinct());
    }

    public static void Pill(RunGroup run_group, string duty_name) => Draw(run_group, duty_name, run_group.Name, PillSize.Normal);

    public static void PillWithCount(RunGroup run_group, string duty_name, int run_count)
    {
        Draw(run_group, duty_name, run_group.NameWithCount(run_count), PillSize.Normal);
    }

    public static float WidthWithCount(RunGroup run_group, string duty_name, int run_count)
    {
        var label = Label(run_group, duty_name, run_group.NameWithCount(run_count));
        return DutyTag(run_group) is { } dutyTag
            ? HaveWeMet.Pill.Width(label, false, TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag))
            : DefaultTagLabel.TextWidth(label);
    }

    public static void NamePill(RunGroup run_group, int run_count)
    {
        var countedName = run_group.NameWithCount(run_count);
        if (DutyTag(run_group) is { } dutyTag)
        {
            HaveWeMet.Pill.DrawStatic(countedName, PillStyle.FromUiColor(dutyTag.Color), TooltipOf(run_group, dutyTag), TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag));
        }
        else
        {
            DefaultTagLabel.Text(countedName);
        }
    }

    public static float NameWidth(RunGroup run_group, int run_count)
    {
        var countedName = run_group.NameWithCount(run_count);
        return DutyTag(run_group) is { } dutyTag
            ? HaveWeMet.Pill.Width(countedName, false, TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag))
            : DefaultTagLabel.TextWidth(countedName);
    }

    public static void Heading(RunGroup run_group, string duty_name)
    {
        var title = Title(run_group, duty_name);
        var headingWidth = DutyTag(run_group) is { } dutyTag
            ? HaveWeMet.Pill.Width(title, false, TagPill.Icon(dutyTag), PillSize.Heading, TagPill.Icon(dutyTag))
            : PanelText.HeadingWidth(title);
        DefaultTagLabel.CenterHeading(headingWidth);
        Draw(run_group, duty_name, run_group.Name, PillSize.Heading);
    }

    private static void Draw(RunGroup run_group, string duty_name, string group_name, PillSize pill_size)
    {
        var label = Label(run_group, duty_name, group_name);
        if (DutyTag(run_group) is { } dutyTag)
        {
            HaveWeMet.Pill.DrawStatic(label, PillStyle.FromUiColor(dutyTag.Color), TooltipOf(run_group, dutyTag), TagPill.Icon(dutyTag), pill_size, TagPill.Icon(dutyTag));
        }
        else if (pill_size == PillSize.Heading)
        {
            PanelText.Heading(label);
        }
        else
        {
            DefaultTagLabel.Text(label);
        }
    }

    private static string Label(RunGroup run_group, string duty_name, string group_name)
    {
        return $"{group_name} - {(run_group.SpansDuties ? Language.TreasureDungeons : DutyTag(run_group)?.Name ?? duty_name)}";
    }

    private static string TooltipOf(RunGroup run_group, Tag duty_tag)
    {
        return string.Format(TagTooltipFormat, run_group.SpansDuties ? string.Empty : duty_tag.Description).Trim();
    }

    private static Tag? DutyTag(RunGroup run_group)
    {
        return ServiceContext.TagService.GetDefaultTag(TagType.Duty, run_group.TerritoryId) is { IsHidden: false } dutyTag ? dutyTag : null;
    }

    #endregion
}
