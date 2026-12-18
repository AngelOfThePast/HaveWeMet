using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class TagComponent : ConfigViewComponent
{
    #region Fields

    private const int MaxNameLength = 20;
    private const string AddTagTooltip = "Add tag";
    private const string EmptyListText = "None";
    private const float SectionSpacing = 2f;
    private const float RowPadding = 4f;
    private const string DefaultTabLabel = "Default";
    private const string CustomTabLabel = "Custom";
    private const string HiddenTabLabel = "Hidden";
    private const string HiddenCaption = "Hidden tags stay on players but are not shown. Select one and turn off Hide Everywhere to show it again.";
    private const string NothingHiddenText = "Nothing is hidden.";
    private const string SearchHint = "search tags";
    private const string NoMatchText = "No tags match your search.";
    private const int MaxSearchLength = 80;
    private const string AllTypesLabel = "All Types";
    private const int TypeFilterWidth = 140;
    private const string AllSubtypesLabel = "All";
    private const int SubtypeFilterWidth = 180;
    private const string PhantomJobsName = "Phantom Jobs";
    private const string CraftersName = "Crafters";
    private const string GatherersName = "Gatherers";
    private const uint GathererCategory = 32;
    private const string FieldOpZonesName = "Zones";
    private const string FieldOpRaidsName = "Raids";
    private const string CriticalEngagementsName = "Critical Engagements";
    private const string NotoriousMonstersName = "Notorious Monsters";
    private static readonly TagSection CustomSection = new(tag => tag.Type == TagType.Custom, "Your Tags", "Tags you made and add to players yourself.");
    private static readonly TagSection JobSection = new(tag => tag.Type is TagType.Job or TagType.PhantomJob, "Jobs", "Added when you see a player on a job or phantom job.", JobSubtype);
    private static readonly TagSection DutySection = new(tag => tag.Type == TagType.Duty &&
                                                                !IsFieldOpDuty(tag), "Duties", "Added when you are in a duty with a player.", DutySubtype);
    private static readonly TagSection FieldOpSection = new(tag => tag.Type is TagType.CriticalEngagement or TagType.NotoriousMonster ||
                                                                   IsFieldOpDuty(tag), "Field Ops", "Field op zones, field op raids, critical engagements and notorious monsters you have been in.", FieldOpSubtype);
    private static readonly TagSection AreaSection = new(tag => tag.Type == TagType.Area, "Areas", "Shown on the overworld areas you visit, with the emblem of their region.", AreaSubtype);
    private static readonly TagSection MarkerSection = new(tag => tag.Type == TagType.Marker &&
                                                                  !PvpMarkers.IsMedal(tag.GameId), "Markers", "Shown on a player's encounter when something happens, like leaving early.");
    private static readonly TagSection MedalSection = new(tag => tag.Type == TagType.Marker &&
                                                                 PvpMarkers.IsMedal(tag.GameId), "Medals", "Given to players in PvP matches for their results, like most kills on their team.");
    private static readonly TagSection[] DefaultSections = [JobSection, DutySection, FieldOpSection, AreaSection, MarkerSection, MedalSection];
    private static readonly TagSection[] AllSections = [CustomSection, JobSection, DutySection, FieldOpSection, AreaSection, MarkerSection, MedalSection];
    private readonly NewItemInput NewTagInput = new("AddTagInput", Language.NewTagHint, AddTagTooltip, string.Empty, MaxNameLength);
    private readonly PillTabs Tabs = new("TagTabs");
    private readonly ClickableRows TagRows = new();
    private readonly TagEditPanel EditPanel;
    private int ShownTabIndex;
    private string SearchText = string.Empty;
    private int TypeFilterIndex;
    private int SubtypeFilterIndex;

    #endregion

    #region Properties

    private TagSection? ChosenSection => this.TypeFilterIndex == 0 ? null : DefaultSections[this.TypeFilterIndex - 1];

    private bool IsSearching => this.SearchText.Trim().Length > 0;

    #endregion

    #region Constructors

    public TagComponent()
    {
        this.EditPanel = new TagEditPanel(this.NotifyConfigChanged);
    }

    #endregion

    #region Methods

    private static bool IsFieldOpDuty(Tag tag)
    {
        return tag.Type == TagType.Duty &&
               DutyCategories.IsFieldOp(tag.GameId);
    }

    private static TagSubtype JobSubtype(Tag tag)
    {
        if (tag.Type == TagType.PhantomJob)
        {
            return new TagSubtype((uint)JobRoleData.DisplayOrder.Length + 2, PhantomJobsName);
        }

        return JobRoleData.RoleOf(tag.GameId) is { } role
            ? new TagSubtype((uint)Array.IndexOf(JobRoleData.DisplayOrder, role), JobRoleData.NameOf(role))
            : CrafterOrGatherer(tag.GameId);
    }

    private static TagSubtype CrafterOrGatherer(uint job_id)
    {
        return Sheets.ClassJobSheet.GetRowOrDefault(job_id)?.ClassJobCategory.RowId == GathererCategory
            ? new TagSubtype((uint)JobRoleData.DisplayOrder.Length + 1, GatherersName)
            : new TagSubtype((uint)JobRoleData.DisplayOrder.Length, CraftersName);
    }

    private static TagSubtype AreaSubtype(Tag tag)
    {
        var territory = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRowOrDefault(tag.GameId);
        return new TagSubtype(territory?.PlaceNameRegion.RowId ?? 0, territory?.PlaceNameRegion.ValueNullable?.Name.ExtractText() ?? string.Empty);
    }

    private static TagSubtype DutySubtype(Tag tag)
    {
        var (order, name) = DefaultTagCatalog.DutyType(tag.GameId);
        return new TagSubtype(order, name);
    }

    private static TagSubtype FieldOpSubtype(Tag tag)
    {
        return tag.Type switch
        {
            TagType.Duty => new TagSubtype(0, FieldOpZonesName),
            TagType.CriticalEngagement when FieldOpRaids.All.Any(r => r.Id == tag.GameId) => new TagSubtype(1, FieldOpRaidsName),
            TagType.CriticalEngagement => new TagSubtype(2, CriticalEngagementsName),
            _ => new TagSubtype(3, NotoriousMonstersName),
        };
    }

    public override void Draw()
    {
        this.ClearSelectionOnTabChange();
        this.Tabs.Draw(
        [
            new PillTab(DefaultTabLabel, this.DrawDefaultTab),
            new PillTab(CustomTabLabel, this.DrawCustomTab),
            new PillTab(HiddenTabLabel, () => this.DrawSearchAndColumns(this.DrawHiddenList)),
        ]);
    }

    private void ClearSelectionOnTabChange()
    {
        if (this.Tabs.CurrentIndex == this.ShownTabIndex)
        {
            return;
        }

        this.ShownTabIndex = this.Tabs.CurrentIndex;
        this.EditPanel.Select(0);
    }

    private void DrawDefaultTab()
    {
        this.DrawSearchAndColumns(() => this.DrawTagList(this.FilteredDefaultSections(), false), this.DrawTypeFilter);
    }

    private void DrawTypeFilter()
    {
        ImGui.SameLine();
        if (Helper.Combo("TagTypeFilter", ref this.TypeFilterIndex, DefaultSections.Select(s => s.Heading)
                                                                                   .Prepend(AllTypesLabel), TypeFilterWidth, false, false))
        {
            this.SubtypeFilterIndex = 0;
        }

        if (this.ChosenSection is not { SubtypeOf: not null } section)
        {
            return;
        }

        ImGui.SameLine();
        Helper.Combo("TagSubtypeFilter", ref this.SubtypeFilterIndex, SubtypesOf(section).Select(s => s.Name)
                                                                                         .Prepend(AllSubtypesLabel), SubtypeFilterWidth, false, false);
    }

    private static List<TagSubtype> SubtypesOf(TagSection section)
    {
        return ServiceContext.TagService.GetAllTags()
        .Where(t => !t.IsHidden &&
                    section.Includes(t))
        .Select(section.SubtypeOf!)
        .Distinct()
        .OrderBy(s => s.Order)
        .ThenBy(s => s.Name)
        .ToList();
    }

    private IEnumerable<TagSection> FilteredDefaultSections()
    {
        if (this.ChosenSection is not { } section)
        {
            return DefaultSections;
        }

        var subtypes = section.SubtypeOf == null ? [] : SubtypesOf(section);
        if (this.SubtypeFilterIndex == 0 ||
            this.SubtypeFilterIndex > subtypes.Count)
        {
            return [section];
        }

        var subtype = subtypes[this.SubtypeFilterIndex - 1];
        return [section with { Includes = tag => section.Includes(tag) &&
                                                 section.SubtypeOf!(tag) == subtype, Heading = subtype.Name }];
    }

    private void DrawCustomTab()
    {
        this.DrawNewTagInput();
        ImGuiHelpers.ScaledDummy(SectionSpacing);
        this.DrawSearchAndColumns(() => this.DrawTagList([CustomSection], false));
    }

    private void DrawHiddenList()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(HiddenCaption);
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        this.DrawTagList(AllSections, true);
    }

    private static float ColumnWidth()
    {
        return (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
    }

    private void DrawSearchAndColumns(Action draw_tag_list, Action? draw_beside_search = null)
    {
        ImGui.SetNextItemWidth(NewItemInput.FieldWidth * ImGuiHelpers.GlobalScale);
        Helper.GlassSearch("TagSearch", SearchHint, ref this.SearchText, MaxSearchLength);
        draw_beside_search?.Invoke();
        ImGuiHelpers.ScaledDummy(SectionSpacing);
        this.DrawColumns(draw_tag_list);
    }

    private void DrawColumns(Action draw_tag_list)
    {
        using (var column = ImRaii.Child("TagsColumn", new Vector2(ColumnWidth(), 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground))
        {
            if (column.Success)
            {
                draw_tag_list();
            }
        }

        ImGui.SameLine();
        using (var editColumn = ImRaii.Child("TagEditColumn", Vector2.Zero, false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground))
        {
            if (editColumn.Success)
            {
                this.EditPanel.Draw();
            }
        }
    }

    private void DrawNewTagInput()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ColumnWidth() + ImGui.GetStyle().ItemSpacing.X;
        var name = this.NewTagInput.Draw(rightColumnX);
        if (name == null)
        {
            return;
        }

        ServiceContext.TagService.CreateTag(name);
        var created = ServiceContext.TagService.GetTagByName(name);
        if (created != null)
        {
            this.EditPanel.Select(created.Id);
        }

        this.NotifyConfigChanged();
    }

    private bool MatchesSearch(Tag tag)
    {
        var search = this.SearchText.Trim();
        return search.Length == 0 ||
               tag.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               tag.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private void DrawTagList(IEnumerable<TagSection> sections, bool show_hidden_tags)
    {
        if (this.DrawSections(sections, show_hidden_tags))
        {
            return;
        }

        ImGui.TextDisabled(this.IsSearching ? NoMatchText : NothingHiddenText);
    }

    private bool DrawSections(IEnumerable<TagSection> sections, bool show_hidden_tags)
    {
        var shownTags = ServiceContext.TagService.GetAllTags()
            .Where(t => t.IsHidden == show_hidden_tags &&
                        this.MatchesSearch(t))
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var anyDrawn = false;
        foreach (var section in sections)
        {
            var tags = shownTags.Where(section.Includes)
                                .ToList();
            if ((show_hidden_tags ||
                 this.IsSearching) &&
                tags.Count == 0)
            {
                continue;
            }

            this.DrawTagSection(section.Heading, section.Caption, tags);
            anyDrawn = true;
        }

        return anyDrawn;
    }

    private void DrawTagSection(string heading, string caption, IReadOnlyList<Tag> tags)
    {
        ImGui.TextUnformatted(heading);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(caption);
        }

        Gw.BeginCard(0f, null);
        if (tags.Count == 0)
        {
            ImGui.TextDisabled(EmptyListText);
        }

        for (var i = 0; i < tags.Count; i++)
        {
            this.DrawTagRow(tags[i], i == 0);
        }

        Gw.EndCard();
        ImGuiHelpers.ScaledDummy(SectionSpacing);
    }

    private void DrawTagRow(Tag tag, bool is_first)
    {
        using var id = ImRaii.PushId(tag.Id);
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var padding = RowPadding * ImGuiHelpers.GlobalScale;
        var rowHeight = Pill.Height + (padding * 2f);

        if (!is_first)
        {
            DrawRowDivider(rowMin, rowWidth);
        }

        ImGui.Dummy(new Vector2(rowWidth, rowHeight));
        if (this.TagRows.Draw(tag.Id, rowMin, rowWidth, false, tag.Id == this.EditPanel.SelectedTagId))
        {
            this.EditPanel.Select(tag.Id);
        }

        DrawTagPill(tag, rowMin + new Vector2(padding, padding));
        DrawPlayerCount(tag.Id, rowMin, rowWidth, rowHeight, padding);
    }

    private static void DrawRowDivider(Vector2 row_min, float row_width)
    {
        var y = row_min.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
        ImGui.GetWindowDrawList().AddLine(new Vector2(row_min.X, y), new Vector2(row_min.X + row_width, y), ImGui.GetColorU32(ImGuiCol.Separator));
    }

    private static void DrawTagPill(Tag tag, Vector2 position)
    {
        var resume = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(position);
        TagPill.Draw("##TagPill", tag);
        ImGui.SetCursorScreenPos(resume);
    }

    private static void DrawPlayerCount(int tag_id, Vector2 row_min, float row_width, float row_height, float padding)
    {
        var text = TagEditPanel.PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(tag_id));
        var size = ImGui.CalcTextSize(text);
        var position = new Vector2(row_min.X + row_width - padding - size.X, row_min.Y + ((row_height - size.Y) / 2f));
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(ImGuiCol.TextDisabled), text);
    }

    #endregion

    #region Nested Classes

    private readonly record struct TagSubtype(uint Order, string Name);

    private readonly record struct TagSection(Func<Tag, bool> Includes, string Heading, string Caption, Func<Tag, TagSubtype>? SubtypeOf = null);

    #endregion
}
