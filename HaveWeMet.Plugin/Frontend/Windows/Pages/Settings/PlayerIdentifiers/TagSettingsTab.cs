using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class TagSettingsTab : SettingsScreenBase
{
    #region Fields

    private const int MaxNameLength = 20;
    private const float SectionSpacing = 2f;
    private const float RowPadding = 4f;
    private const int MaxSearchLength = 80;
    private const int TypeFilterWidth = 140;
    private const int SubtypeFilterWidth = 180;
    private const uint GathererCategory = 32;
    private string SearchText = string.Empty;
    private int TypeFilterIndex;
    private int SubtypeFilterIndex;

    #endregion

    #region Properties

    private static TagSection CustomSection => new(t => t.Type == TagType.Custom, Language.YourTags, Language.YourTagsCaption);

    private static TagSection JobSection => new(t => t.Type == TagType.Job || t.Type == TagType.PhantomJob, Language.Jobs, Language.JobTagsCaption, JobSubtype);

    private static TagSection DutySection => new(t => t.Type == TagType.Duty && !DutyCategories.IsFieldOp(t.GameId), Language.Duties, Language.DutyTagsCaption, DutySubtype);

    private static TagSection FieldOpSection => new(IsFieldOpTag, Language.FieldOps, Language.FieldOpTagsCaption, FieldOpSubtype);

    private static TagSection AreaSection => new(t => t.Type == TagType.Area, Language.Areas, Language.AreaTagsCaption, AreaSubtype);

    private static TagSection MarkerSection => new(t => t.Type == TagType.Marker && !PvpMarkers.IsMedal(t.GameId), Language.Markers, Language.MarkerTagsCaption);

    private static TagSection MedalSection => new(t => t.Type == TagType.Marker && PvpMarkers.IsMedal(t.GameId), Language.Medals, Language.MedalTagsCaption);

    private static TagSection[] DefaultSections => [JobSection, DutySection, FieldOpSection, AreaSection, MarkerSection, MedalSection];

    private static TagSection[] AllSections => [CustomSection, JobSection, DutySection, FieldOpSection, AreaSection, MarkerSection, MedalSection];

    private NewItemInput NewTagInput { get; } = new("AddTagInput", Language.NewTagHint, Language.AddTag, string.Empty, MaxNameLength);
    private TabSelector Tabs { get; } = new("TagTabs");
    private ClickableRows TagRows { get; } = new();
    private TagEditPanel EditPanel { get; }
    private int ShownTabIndex { get; set; }

    private TagSection? ChosenSection => this.TypeFilterIndex == 0 ? null : DefaultSections[this.TypeFilterIndex - 1];

    private bool IsSearching => this.SearchText.Trim().Length > 0;

    #endregion

    #region Constructors

    public TagSettingsTab()
    {
        this.EditPanel = new TagEditPanel(this.NotifyConfigChanged);
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        if (this.Tabs.CurrentIndex != this.ShownTabIndex)
        {
            this.ShownTabIndex = this.Tabs.CurrentIndex;
            this.EditPanel.Select(0);
        }

        this.Tabs.Draw(
        [
            new TabOption(Language.DefaultTagsTab, this.DrawDefaultTab),
            new TabOption(Language.CustomTagsTab, this.DrawCustomTab),
            new TabOption(Language.HiddenTagsTab, this.DrawHiddenTab),
        ]);
    }

    private void DrawDefaultTab()
    {
        this.DrawSearch();
        this.DrawTypeFilter();
        this.DrawColumns(this.FilteredDefaultSections(), false);
    }

    private void DrawTypeFilter()
    {
        ImGui.SameLine();
        var typeNames = DefaultSections.Select(s => s.Heading)
                                       .Prepend(Language.AllTypes);
        if (Dropdown.Draw("TagTypeFilter", ref this.TypeFilterIndex, typeNames, TypeFilterWidth))
        {
            this.SubtypeFilterIndex = 0;
        }

        var section = this.ChosenSection;
        if (section != null && section.SubtypeOf != null)
        {
            var subtypeNames = SubtypesOf(section).Select(s => s.Name)
                                                  .Prepend(Language.All);
            ImGui.SameLine();
            Dropdown.Draw("TagSubtypeFilter", ref this.SubtypeFilterIndex, subtypeNames, SubtypeFilterWidth);
        }
    }

    private void DrawCustomTab()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ColumnWidth() + ImGui.GetStyle().ItemSpacing.X;
        var newTagName = this.NewTagInput.Draw(rightColumnX);
        if (newTagName != null)
        {
            ServiceContext.TagService.CreateTag(newTagName);
            var createdTag = ServiceContext.TagService.GetTagByName(newTagName);
            this.EditPanel.Select(createdTag?.Id ?? 0);
            this.NotifyConfigChanged();
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        this.DrawSearch();
        this.DrawColumns([CustomSection], false);
    }

    private void DrawHiddenTab()
    {
        this.DrawSearch();
        this.DrawColumns(AllSections, true);
    }

    private void DrawSearch()
    {
        ImGui.SetNextItemWidth(NewItemInput.FieldWidth * ImGuiHelpers.GlobalScale);
        GlassControls.SearchField("TagSearch", Language.SearchTagsHint, ref this.SearchText, MaxSearchLength);
    }

    private void DrawColumns(IEnumerable<TagSection> sections, bool show_hidden_tags)
    {
        ImGuiHelpers.ScaledDummy(SectionSpacing);
        using (var column = ImRaii.Child("TagsColumn", new Vector2(ColumnWidth(), 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground))
        {
            if (column.Success)
            {
                this.DrawTagList(sections, show_hidden_tags);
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

    private void DrawTagList(IEnumerable<TagSection> sections, bool show_hidden_tags)
    {
        if (show_hidden_tags)
        {
            using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            {
                PanelText.Wrapped(Language.HiddenTagsCaption);
            }

            ImGuiHelpers.ScaledDummy(SectionSpacing);
        }

        var shownTags = ServiceContext.TagService.GetAllTags()
                                                 .Where(t => t.IsHidden == show_hidden_tags && this.MatchesSearch(t))
                                                 .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                                                 .ToList();
        var showsEmptySections = !show_hidden_tags && !this.IsSearching;
        var shownSections = sections.Where(s => showsEmptySections || shownTags.Any(s.Includes))
                                    .ToList();
        foreach (var section in shownSections)
        {
            var tags = shownTags.Where(section.Includes)
                                .ToList();
            ImGui.TextUnformatted(section.Heading);
            using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            {
                PanelText.Wrapped(section.Caption);
            }

            Gw.BeginCard(0f, null);
            if (tags.Count == 0)
            {
                ImGui.TextDisabled(Language.None);
            }

            for (var i = 0; i < tags.Count; i++)
            {
                this.DrawTagRow(tags[i], i == 0);
            }

            Gw.EndCard();
            ImGuiHelpers.ScaledDummy(SectionSpacing);
        }

        if (shownSections.Count == 0)
        {
            ImGui.TextDisabled(this.IsSearching ? Language.NoMatchingTags : Language.NothingHidden);
        }
    }

    private void DrawTagRow(Tag listed_tag, bool is_first)
    {
        using var idScope = ImRaii.PushId(listed_tag.Id);
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var padding = RowPadding * ImGuiHelpers.GlobalScale;
        var rowHeight = Pill.Height + (padding * 2f);
        if (!is_first)
        {
            var y = rowMin.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
            ImGui.GetWindowDrawList().AddLine(new Vector2(rowMin.X, y), new Vector2(rowMin.X + rowWidth, y), ImGui.GetColorU32(ImGuiCol.Separator));
        }

        ImGui.Dummy(new Vector2(rowWidth, rowHeight));
        if (this.TagRows.Draw(listed_tag.Id, rowMin, rowWidth, false, listed_tag.Id == this.EditPanel.SelectedTagId))
        {
            this.EditPanel.Select(listed_tag.Id);
        }

        var nextRow = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(rowMin + new Vector2(padding, padding));
        TagPill.Draw("##TagPill", listed_tag);
        ImGui.SetCursorScreenPos(nextRow);
        DrawPlayerCount(listed_tag.Id, rowMin, rowWidth, rowHeight, padding);
    }

    private static void DrawPlayerCount(int tag_id, Vector2 row_min, float row_width, float row_height, float padding)
    {
        var countText = TagEditPanel.PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(tag_id));
        var countSize = ImGui.CalcTextSize(countText);
        var position = new Vector2(row_min.X + row_width - padding - countSize.X, row_min.Y + ((row_height - countSize.Y) / 2f));
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(ImGuiCol.TextDisabled), countText);
    }

    #endregion

    #region Layout

    private static float ColumnWidth()
    {
        return (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
    }

    #endregion

    #region Loading

    private IEnumerable<TagSection> FilteredDefaultSections()
    {
        var section = this.ChosenSection;
        if (section == null)
        {
            return DefaultSections;
        }

        var subtypes = section.SubtypeOf == null ? [] : SubtypesOf(section);
        if (this.SubtypeFilterIndex == 0 || this.SubtypeFilterIndex > subtypes.Count)
        {
            return [section];
        }

        var subtype = subtypes[this.SubtypeFilterIndex - 1];
        return [section with { Includes = t => section.Includes(t) && section.SubtypeOf!(t) == subtype, Heading = subtype.Name }];
    }

    private static List<TagSubtype> SubtypesOf(TagSection section)
    {
        return ServiceContext.TagService.GetAllTags()
                                        .Where(t => !t.IsHidden && section.Includes(t))
                                        .Select(section.SubtypeOf!)
                                        .Distinct()
                                        .OrderBy(s => s.Order)
                                        .ThenBy(s => s.Name)
                                        .ToList();
    }

    private bool MatchesSearch(Tag listed_tag)
    {
        var search = this.SearchText.Trim();
        return listed_tag.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               listed_tag.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFieldOpTag(Tag listed_tag)
    {
        return listed_tag.Type == TagType.CriticalEngagement || listed_tag.Type == TagType.NotoriousMonster || (listed_tag.Type == TagType.Duty && DutyCategories.IsFieldOp(listed_tag.GameId));
    }

    private static TagSubtype JobSubtype(Tag listed_tag)
    {
        if (listed_tag.Type == TagType.PhantomJob)
        {
            return new TagSubtype((uint)JobRoleLookup.DisplayOrder.Length + 2, Language.PhantomJobs);
        }

        var role = JobRoleLookup.RoleOf(listed_tag.GameId);
        return role == null
            ? CrafterOrGatherer(listed_tag.GameId)
            : new TagSubtype((uint)Array.IndexOf(JobRoleLookup.DisplayOrder, role.Value), JobRoleLookup.NameOf(role.Value));
    }

    private static TagSubtype CrafterOrGatherer(uint job_id)
    {
        return Sheets.ClassJobSheet.GetRowOrDefault(job_id)?.ClassJobCategory.RowId == GathererCategory
            ? new TagSubtype((uint)JobRoleLookup.DisplayOrder.Length + 1, Language.Gatherers)
            : new TagSubtype((uint)JobRoleLookup.DisplayOrder.Length, Language.Crafters);
    }

    private static TagSubtype AreaSubtype(Tag listed_tag)
    {
        var territory = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRowOrDefault(listed_tag.GameId);
        return new TagSubtype(territory?.PlaceNameRegion.RowId ?? 0, territory?.PlaceNameRegion.ValueNullable?.Name.ExtractText() ?? string.Empty);
    }

    private static TagSubtype DutySubtype(Tag listed_tag)
    {
        var (order, typeName) = DefaultTagCatalog.DutyType(listed_tag.GameId);
        return new TagSubtype(order, typeName);
    }

    private static TagSubtype FieldOpSubtype(Tag listed_tag)
    {
        return listed_tag.Type switch
        {
            TagType.Duty => new TagSubtype(0, Language.Zones),
            TagType.CriticalEngagement when FieldOpRaids.All.Any(r => r.Id == listed_tag.GameId) => new TagSubtype(1, Language.FieldOpRaids),
            TagType.CriticalEngagement => new TagSubtype(2, Language.CriticalEngagements),
            _ => new TagSubtype(3, Language.NotoriousMonsters),
        };
    }

    #endregion

    #region Nested Classes

    private readonly record struct TagSubtype(uint Order, string Name);

    private sealed record TagSection(Func<Tag, bool> Includes, string Heading, string Caption, Func<Tag, TagSubtype>? SubtypeOf = null);

    #endregion
}
