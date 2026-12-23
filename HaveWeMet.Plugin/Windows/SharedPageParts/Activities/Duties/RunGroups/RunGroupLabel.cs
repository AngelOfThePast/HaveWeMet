using System.Linq;

namespace HaveWeMet;

public static class RunGroupLabel
{
    #region Drawing

    public static void Heading(RunGroup run_group, string duty_name)
    {
        var title = Title(run_group, duty_name);
        DefaultTagLabel.CenterHeading(Width(run_group, title, PillSize.Heading));
        Draw(run_group, title, PillSize.Heading);
    }

    public static void TitlePill(RunGroup run_group, string duty_name) => Draw(run_group, Title(run_group, duty_name), PillSize.Normal);

    public static void PillWithCount(RunGroup run_group, string duty_name, int run_count)
    {
        Draw(run_group, TitleWithCount(run_group, duty_name, run_count), PillSize.Normal);
    }

    public static void NamePill(RunGroup run_group, int run_count) => Draw(run_group, run_group.NameWithCount(run_count), PillSize.Normal);

    private static void Draw(RunGroup run_group, string label, PillSize pill_size)
    {
        var dutyTag = DutyTag(run_group);
        if (dutyTag != null)
        {
            var icon = TagPill.Icon(dutyTag);
            var tooltip = run_group.SpansDuties ? Language.RunGroupDescription : $"{dutyTag.Description}\n{Language.RunGroupDescription}".Trim();
            Pill.DrawStatic(label, PillStyle.FromUiColor(dutyTag.Color), tooltip, icon, pill_size, icon);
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

    #endregion

    #region Layout

    public static float WidthWithCount(RunGroup run_group, string duty_name, int run_count)
    {
        return Width(run_group, TitleWithCount(run_group, duty_name, run_count), PillSize.Normal);
    }

    public static float NameWidth(RunGroup run_group, int run_count) => Width(run_group, run_group.NameWithCount(run_count), PillSize.Normal);

    private static float Width(RunGroup run_group, string label, PillSize pill_size)
    {
        var dutyTag = DutyTag(run_group);
        if (dutyTag == null)
        {
            return pill_size == PillSize.Heading ? PanelText.HeadingWidth(label) : DefaultTagLabel.TextWidth(label);
        }

        var icon = TagPill.Icon(dutyTag);
        return Pill.Width(label, false, icon, pill_size, icon);
    }

    #endregion

    #region Answers

    public static string Title(RunGroup run_group, string duty_name)
    {
        return $"{run_group.Name} - {DutyNameOf(run_group, duty_name)}";
    }

    private static string TitleWithCount(RunGroup run_group, string duty_name, int run_count)
    {
        return $"{run_group.NameWithCount(run_count)} - {DutyNameOf(run_group, duty_name)}";
    }

    public static string DutyNames(RunGroup run_group)
    {
        return string.Join(' ', run_group.Runs.Select(r => PlayerViewMapper.DutyName(r.TerritoryId))
                                              .Distinct());
    }

    private static string DutyNameOf(RunGroup run_group, string duty_name)
    {
        return run_group.SpansDuties ? Language.TreasureDungeons : DutyTag(run_group)?.Name ?? duty_name;
    }

    #endregion

    #region Helpers

    private static Tag? DutyTag(RunGroup run_group) => DefaultTagLabel.VisibleTag(TagType.Duty, run_group.TerritoryId);

    #endregion
}
