using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class PlayerNotesComponent : ViewComponent
{
    #region Fields

    private const string NotesTabLabel = "Notes";
    private const string NotesHint = "Personal notes about this player";
    private const int MinNotesLines = 4;
    private const string GroupsTabLabel = "Groups";
    private const string TagsTabLabel = "Tags";
    private const string GroupsHelp = "Groups are sets of players. Inherited groups come from defaults and list syncs and can't be removed here.";
    private const string PlayerGroupsLabel = "Player Groups";
    private const string PlayerGroupsHelp = "The groups you added this player to yourself.";
    private const string PlayerAddedHeading = "Added by you";
    private const string InheritedHeading = "Inherited";
    private static readonly PillAction RemoveGroupAction = new(FontAwesomeIcon.Trash, "Remove from this group");
    private static readonly PillAction MakePlayerAddedAction = new(FontAwesomeIcon.Plus, "Add to this group yourself");
    private const string TagsHelp = "Tags are quick ways to recognize a player. Job and duty tags are added for you as you meet them; your own tags are added here.";
    private const string AddTagsLabel = "Add Tags";
    private const string PlayerTagsHelp = "The tags you added to this player yourself.";
    private const string CustomTagsHeading = "Added by you";
    private const string JobTagsHeading = "Jobs";
    private const string SectionHeadingFormat = "{0} ({1})";
    private const string CustomTagsTabLabel = "Custom";
    private const string DefaultTagsTabLabel = "Default";
    private const string HiddenTagsTabLabel = "Hidden";
    private const string TagSearchHint = "search tags";
    private const int TagSearchMaxLength = 80;
    private const string NoTagsText = "No tags here.";
    private const string NoMatchingTagsText = "No tags match your search.";
    private const string TagMenuPopupId = "##PlayerTagMenu";
    private const float TagMenuWidth = 220f;
    private const string HideTagLabel = "Hide";
    private const string UnhideTagLabel = "Unhide";
    private const string DeleteTagLabel = "Delete";
    private const float HelpSpacing = 4f;
    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("PlayerNotesTabs");
    private readonly PillTabs TagTabs = new("PlayerTagTabs");
    private string TagSearchText = string.Empty;
    private int MenuTagId;
    private bool MenuOpenRequested;

    #endregion

    #region Constructors

    public PlayerNotesComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        var player = this.Presenter.GetSelectedPlayer();
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###PlayerSummaryNotes", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        if (player.IsYourCharacter)
        {
            this.DrawNotes(player);
            return;
        }

        this.Tabs.Draw(
        [
            new PillTab(NotesTabLabel, () => this.DrawNotes(player)),
            new PillTab(GroupsTabLabel, () => DrawCategoriesTab(player)),
            new PillTab(TagsTabLabel, () => this.DrawTagsTab(player)),
        ]);
    }

    private void DrawNotes(PlayerView player)
    {
        var notes = player.Notes;
        ImGui.PushID("PlayerNotesText");
        var changed = WrappingTextBox.Draw(ref notes, NotesHint, MinNotesLines);
        ImGui.PopID();
        if (changed)
        {
            player.Notes = notes;
            ServiceContext.PlayerDataService.UpdatePlayerNotes(player.Id, notes);
        }
    }

    private static void DrawCategoriesTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(GroupsHelp);
        }

        DrawPlayerGroupsCombo(player);
        DrawGroupPillSection(PlayerAddedHeading, player, player.GroupPills.Where(p => p.IsPlayerAdded)
                                                                          .ToList());
        DrawGroupPillSection(InheritedHeading, player, player.GroupPills.Where(p => !p.IsPlayerAdded)
                                                                        .ToList());
    }

    private static void DrawPlayerGroupsCombo(PlayerView player)
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories(false)
            .Select(c => new Helper.CheckOption(c.Id, c.Name))
            .ToList();
        var playerAddedIds = player.GroupPills.Where(p => p.IsPlayerAdded)
                                              .Select(p => p.Category.Id)
                                              .ToList();
        var previousIds = playerAddedIds.ToList();

        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            changed = Helper.CheckCombo(PlayerGroupsLabel, groupOptions, playerAddedIds, PlayerGroupsHelp);
        }

        if (!changed)
        {
            return;
        }

        foreach (var addedId in playerAddedIds.Except(previousIds))
        {
            AddPlayerGroup(player, addedId);
        }

        foreach (var removedId in previousIds.Except(playerAddedIds))
        {
            RemovePlayerGroup(player, removedId);
        }
    }

    private static void AddPlayerGroup(PlayerView player, int category_id)
    {
        var category = ServiceContext.CategoryService.GetCategoryById(category_id);
        if (category == null)
        {
            return;
        }

        PlayerCategoryService.AssignCategoryToPlayer(player.Id, category_id, GroupSource.Manual);
        player.MarkGroupPlayerAdded(category);
    }

    private static void RemovePlayerGroup(PlayerView player, int category_id)
    {
        PlayerCategoryService.RemoveSourceFromPlayer(player.Id, category_id, GroupSource.Manual);
        player.UnmarkGroupPlayerAdded(category_id);
    }

    private static void DrawGroupPillSection(string heading, PlayerView player, IReadOnlyList<GroupPillView> pills)
    {
        if (pills.Count == 0)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled(heading);
        for (var i = 0; i < pills.Count; i++)
        {
            if (i > 0)
            {
                PlaceNextPill(PillWidth(pills[i]));
            }

            DrawGroupPill(player, pills[i]);
        }
    }

    private static void PlaceNextPill(float pill_width)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < pill_width)
        {
            ImGui.NewLine();
        }
    }

    private static float PillWidth(GroupPillView pill)
    {
        return Pill.Width(pill.Category.Name, PillActionFor(pill).HasValue);
    }

    private static PillAction? PillActionFor(GroupPillView pill)
    {
        if (pill.IsPlayerAdded)
        {
            return RemoveGroupAction;
        }

        return pill.CanBecomePlayerAdded ? MakePlayerAddedAction : null;
    }

    private static void DrawGroupPill(PlayerView player, GroupPillView pill)
    {
        var style = PillStyle.FromUiColor(PlayerConfigService.GetCategoryColor(pill.Category));
        var actionClicked = Pill.Draw($"##GroupPill{pill.Category.Id}", pill.Category.Name, style, PillActionFor(pill), pill.InheritedSourceText);
        if (!actionClicked)
        {
            return;
        }

        if (pill.IsPlayerAdded)
        {
            RemovePlayerGroup(player, pill.Category.Id);
        }
        else
        {
            AddPlayerGroup(player, pill.Category.Id);
        }
    }

    private void DrawTagsTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(TagsHelp);
        }

        this.TagTabs.Draw(
        [
            new PillTab(CustomTagsTabLabel, () => this.DrawCustomTags(player)),
            new PillTab(DefaultTagsTabLabel, () => this.DrawTagList(player, this.ShownTags(player, false).Where(t => t.IsDefault))),
            new PillTab(HiddenTagsTabLabel, () => this.DrawTagList(player, this.ShownTags(player, true))),
        ]);
        this.DrawTagMenu(player);
    }

    private void DrawCustomTags(PlayerView player)
    {
        DrawPlayerTagsCombo(player);
        this.DrawTagList(player, this.ShownTags(player, false).Where(t => !t.IsDefault));
    }

    private void DrawTagList(PlayerView player, IEnumerable<Tag> tags)
    {
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.SetNextItemWidth(NewItemInput.FieldWidth * ImGuiHelpers.GlobalScale);
        Helper.GlassSearch("PlayerTagSearch", TagSearchHint, ref this.TagSearchText, TagSearchMaxLength);

        var byType = tags.ToLookup(t => t.Type);
        var anyDrawn = this.DrawTagPillSection(CustomTagsHeading, byType[TagType.Custom].ToList());
        anyDrawn |= this.DrawTagPillSection(JobTagsHeading, byType[TagType.Job].ToList());
        anyDrawn |= this.DrawDutyTagSections(byType[TagType.Duty]);
        if (anyDrawn)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled(this.TagSearchText.Trim().Length > 0 ? NoMatchingTagsText : NoTagsText);
    }

    private bool DrawDutyTagSections(IEnumerable<Tag> duty_tags)
    {
        var byDutyType = duty_tags
            .GroupBy(t => DefaultTagCatalog.DutyType(t.GameId))
            .OrderBy(g => g.Key.Order);

        var anyDrawn = false;
        foreach (var group in byDutyType)
        {
            anyDrawn |= this.DrawTagPillSection(group.Key.Name, group.ToList());
        }

        return anyDrawn;
    }

    private bool DrawTagPillSection(string heading, IReadOnlyList<Tag> tags)
    {
        if (tags.Count == 0)
        {
            return false;
        }

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled(string.Format(SectionHeadingFormat, heading, tags.Count));
        for (var i = 0; i < tags.Count; i++)
        {
            if (i > 0)
            {
                PlaceNextPill(TagPill.Width(tags[i]));
            }

            if (!TagPill.DrawClickable($"##TagPill{tags[i].Id}", tags[i]))
            {
                continue;
            }

            this.MenuTagId = tags[i].Id;
            this.MenuOpenRequested = true;
        }

        return true;
    }

    private void DrawTagMenu(PlayerView player)
    {
        if (this.MenuOpenRequested)
        {
            ImGui.OpenPopup(TagMenuPopupId);
            this.MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(TagMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = Helper.BeginCardPopup(TagMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var tag = ServiceContext.TagService.GetTagById(this.MenuTagId);
        if (tag == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        var isHidden = PlayerTagService.IsHidden(tag, player.TagVisibilities);
        if (Helper.CardMenuItem(isHidden ? UnhideTagLabel : HideTagLabel, isHidden ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash))
        {
            ToggleTagHidden(player, tag);
        }

        if (!tag.IsDefault &&
            Helper.CardMenuItem(DeleteTagLabel, FontAwesomeIcon.Trash))
        {
            RemovePlayerTag(player, tag.Id);
        }
    }

    private static void ToggleTagHidden(PlayerView player, Tag tag)
    {
        var visibility = PlayerTagService.ToggleHidden(player.Id, tag, player.TagVisibilities);
        if (visibility == TagVisibility.Inherit)
        {
            player.TagVisibilities.Remove(tag.Id);
        }
        else
        {
            player.TagVisibilities[tag.Id] = visibility;
        }
    }

    private IEnumerable<Tag> ShownTags(PlayerView player, bool hidden)
    {
        return CurrentTags(player).Where(t => PlayerTagService.IsHidden(t, player.TagVisibilities) == hidden &&
                                              this.MatchesTagSearch(t));
    }

    private bool MatchesTagSearch(Tag tag)
    {
        var search = this.TagSearchText.Trim();
        return search.Length == 0 ||
               tag.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               tag.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static List<Tag> CurrentTags(PlayerView player)
    {
        return player.AssignedTags
            .Select(t => ServiceContext.TagService.GetTagById(t.Id) ?? t)
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void DrawPlayerTagsCombo(PlayerView player)
    {
        var tagOptions = ServiceContext.TagService.GetAllTags()
            .Where(t => !t.IsDefault)
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Select(t => new Helper.CheckOption(t.Id, t.Name))
            .ToList();
        var assignedIds = player.AssignedTags.Where(t => !t.IsDefault)
                                             .Select(t => t.Id)
                                             .ToList();
        var previousIds = assignedIds.ToList();

        bool changed;
        using (ImRaii.Disabled(tagOptions.Count == 0))
        {
            changed = Helper.CheckCombo(AddTagsLabel, tagOptions, assignedIds, PlayerTagsHelp);
        }

        if (!changed)
        {
            return;
        }

        foreach (var addedId in assignedIds.Except(previousIds))
        {
            AddPlayerTag(player, addedId);
        }

        foreach (var removedId in previousIds.Except(assignedIds))
        {
            RemovePlayerTag(player, removedId);
        }
    }

    private static void AddPlayerTag(PlayerView player, int tag_id)
    {
        var tag = ServiceContext.TagService.GetTagById(tag_id);
        if (tag == null ||
            player.AssignedTags.Any(a => a.Id == tag_id))
        {
            return;
        }

        PlayerTagService.AssignTag(player.Id, tag_id);
        player.AssignedTags.Add(tag);
        player.UnassignedTags.RemoveAll(unassigned => unassigned.Id == tag_id);
    }

    private static void RemovePlayerTag(PlayerView player, int tag_id)
    {
        var tag = player.AssignedTags.FirstOrDefault(a => a.Id == tag_id);
        if (tag == null)
        {
            return;
        }

        PlayerTagService.UnassignTagFromPlayer(player.Id, tag_id);
        player.AssignedTags.Remove(tag);
        player.UnassignedTags.Add(tag);
    }

    #endregion
}
