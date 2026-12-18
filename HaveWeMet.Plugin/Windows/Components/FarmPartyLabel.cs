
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
        return DutyTag(farm) is { } tag
            ? HaveWeMet.Pill.Width(label, false, TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag))
            : DefaultTagLabel.TextWidth(label);
    }

    public static void NamePill(FarmParty farm, int run_count)
    {
        var name = farm.NameWithCount(run_count);
        if (DutyTag(farm) is { } tag)
        {
            HaveWeMet.Pill.DrawStatic(name, PillStyle.FromUiColor(tag.Color), string.Format(TagTooltipFormat, tag.Description).Trim(), TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag));
        }
        else
        {
            DefaultTagLabel.Text(name);
        }
    }

    public static float NameWidth(FarmParty farm, int run_count)
    {
        var name = farm.NameWithCount(run_count);
        return DutyTag(farm) is { } tag
            ? HaveWeMet.Pill.Width(name, false, TagPill.Icon(tag), PillSize.Normal, TagPill.Icon(tag))
            : DefaultTagLabel.TextWidth(name);
    }

    public static void Heading(FarmParty farm, string duty_name)
    {
        var title = Title(farm, duty_name);
        var width = DutyTag(farm) is { } tag
            ? HaveWeMet.Pill.Width(title, false, TagPill.Icon(tag), PillSize.Heading, TagPill.Icon(tag))
            : PanelText.HeadingWidth(title);
        DefaultTagLabel.CenterHeading(width);
        Draw(farm, duty_name, farm.Name, PillSize.Heading);
    }

    private static void Draw(FarmParty farm, string duty_name, string name, PillSize size)
    {
        var label = Label(farm, duty_name, name);
        if (DutyTag(farm) is { } tag)
        {
            HaveWeMet.Pill.DrawStatic(label, PillStyle.FromUiColor(tag.Color), string.Format(TagTooltipFormat, tag.Description).Trim(), TagPill.Icon(tag), size, TagPill.Icon(tag));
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

    private static string Label(FarmParty farm, string duty_name, string name)
    {
        return $"{name} - {DutyTag(farm)?.Name ?? duty_name}";
    }

    private static Tag? DutyTag(FarmParty farm)
    {
        return ServiceContext.TagService.GetDefaultTag(TagType.Duty, farm.TerritoryId) is { IsHidden: false } tag ? tag : null;
    }

    #endregion
}
