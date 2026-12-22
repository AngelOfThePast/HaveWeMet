using System.Linq;

namespace HaveWeMet;

public static class FarmPartyLabel
{
    #region Fields

    private const string TagTooltipFormat = "{0}\nBack to back runs with the same group.";

    #endregion

    #region Methods

    public static string Title(FarmParty farm, string duty_name)
    {
        return Label(farm, duty_name, farm.Name);
    }

    public static string DutyNames(FarmParty farm)
    {
        return string.Join(' ', farm.Runs.Select(r => PlayerViewMapper.DutyName(r.TerritoryId))
                                         .Distinct());
    }

    public static void Pill(FarmParty farm, string duty_name)
    {
        Draw(farm, duty_name, farm.Name, PillSize.Normal);
    }

    public static void PillWithCount(FarmParty farm, string duty_name, int run_count)
    {
        Draw(farm, duty_name, farm.NameWithCount(run_count), PillSize.Normal);
    }

    public static float WidthWithCount(FarmParty farm, string duty_name, int run_count)
    {
        var label = Label(farm, duty_name, farm.NameWithCount(run_count));
        return DutyTag(farm) is { } dutyTag
            ? HaveWeMet.Pill.Width(label, false, TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag))
            : DefaultTagLabel.TextWidth(label);
    }

    public static void NamePill(FarmParty farm, int run_count)
    {
        var countedName = farm.NameWithCount(run_count);
        if (DutyTag(farm) is { } dutyTag)
        {
            HaveWeMet.Pill.DrawStatic(countedName, PillStyle.FromUiColor(dutyTag.Color), TooltipOf(farm, dutyTag), TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag));
        }
        else
        {
            DefaultTagLabel.Text(countedName);
        }
    }

    public static float NameWidth(FarmParty farm, int run_count)
    {
        var countedName = farm.NameWithCount(run_count);
        return DutyTag(farm) is { } dutyTag
            ? HaveWeMet.Pill.Width(countedName, false, TagPill.Icon(dutyTag), PillSize.Normal, TagPill.Icon(dutyTag))
            : DefaultTagLabel.TextWidth(countedName);
    }

    public static void Heading(FarmParty farm, string duty_name)
    {
        var title = Title(farm, duty_name);
        var headingWidth = DutyTag(farm) is { } dutyTag
            ? HaveWeMet.Pill.Width(title, false, TagPill.Icon(dutyTag), PillSize.Heading, TagPill.Icon(dutyTag))
            : PanelText.HeadingWidth(title);
        DefaultTagLabel.CenterHeading(headingWidth);
        Draw(farm, duty_name, farm.Name, PillSize.Heading);
    }

    private static void Draw(FarmParty farm, string duty_name, string farm_name, PillSize pill_size)
    {
        var label = Label(farm, duty_name, farm_name);
        if (DutyTag(farm) is { } dutyTag)
        {
            HaveWeMet.Pill.DrawStatic(label, PillStyle.FromUiColor(dutyTag.Color), TooltipOf(farm, dutyTag), TagPill.Icon(dutyTag), pill_size, TagPill.Icon(dutyTag));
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

    private static string Label(FarmParty farm, string duty_name, string farm_name)
    {
        return $"{farm_name} - {(farm.SpansDuties ? Language.TreasureDungeons : DutyTag(farm)?.Name ?? duty_name)}";
    }

    private static string TooltipOf(FarmParty farm, Tag duty_tag)
    {
        return string.Format(TagTooltipFormat, farm.SpansDuties ? string.Empty : duty_tag.Description).Trim();
    }

    private static Tag? DutyTag(FarmParty farm)
    {
        return ServiceContext.TagService.GetDefaultTag(TagType.Duty, farm.TerritoryId) is { IsHidden: false } dutyTag ? dutyTag : null;
    }

    #endregion
}
