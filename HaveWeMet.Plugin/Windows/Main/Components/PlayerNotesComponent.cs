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
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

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
        Presenter = presenter;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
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
            DrawNotes(player);
            return;
        }

        Tabs.Draw(
        [
            new PillTab(NotesTabLabel, () => DrawNotes(player)),
            new PillTab(GroupsTabLabel, () => DrawCategoriesTab(player)),
            new PillTab(TagsTabLabel, () => DrawTagsTab(player)),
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
        DrawGroupPillSection(PlayerAddedHeading, player, player.GroupPills.Where(pill => pill.IsPlayerAdded).ToList());
        DrawGroupPillSection(InheritedHeading, player, player.GroupPills.Where(pill => !pill.IsPlayerAdded).ToList());
    }

    private static void DrawPlayerGroupsCombo(PlayerView player)
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories(false)
            .Select(category => new Helper.CheckOption(category.Id, category.Name))
            .ToList();
        var playerAddedIds = player.GroupPills.Where(pill => pill.IsPlayerAdded).Select(pill => pill.Category.Id).ToList();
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

    private static void AddPlayerGroup(PlayerView player, int categoryId)
    {
        var category = ServiceContext.CategoryService.GetCategoryById(categoryId);
        if (category == null)
        {
            return;
        }

        PlayerCategoryService.AssignCategoryToPlayer(player.Id, categoryId, GroupSource.Manual);
        player.MarkGroupPlayerAdded(category);
    }

    private static void RemovePlayerGroup(PlayerView player, int categoryId)
    {
        PlayerCategoryService.RemoveSourceFromPlayer(player.Id, categoryId, GroupSource.Manual);
        player.UnmarkGroupPlayerAdded(categoryId);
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

    private static void PlaceNextPill(float pillWidth)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < pillWidth)
        {
            ImGui.NewLine();
        }
    }

    private static float PillWidth(GroupPillView pill) => Pill.Width(pill.Category.Name, PillActionFor(pill).HasValue);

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

        TagTabs.Draw(
        [
            new PillTab(CustomTagsTabLabel, () => DrawCustomTags(player)),
            new PillTab(DefaultTagsTabLabel, () => DrawTagList(player, ShownTags(player, false).Where(tag => tag.IsDefault))),
            new PillTab(HiddenTagsTabLabel, () => DrawTagList(player, ShownTags(player, true))),
        ]);
        DrawTagMenu(player);
    }

    private void DrawCustomTags(PlayerView player)
    {
        DrawPlayerTagsCombo(player);
        DrawTagList(player, ShownTags(player, false).Where(tag => !tag.IsDefault));
    }

    private void DrawTagList(PlayerView player, IEnumerable<Tag> tags)
    {
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.SetNextItemWidth(NewItemInput.FieldWidth * ImGuiHelpers.GlobalScale);
        Helper.GlassSearch("PlayerTagSearch", TagSearchHint, ref TagSearchText, TagSearchMaxLength);

        var byType = tags.ToLookup(tag => tag.Type);
        var anyDrawn = DrawTagPillSection(CustomTagsHeading, byType[TagType.Custom].ToList());
        anyDrawn |= DrawTagPillSection(JobTagsHeading, byType[TagType.Job].ToList());
        anyDrawn |= DrawDutyTagSections(byType[TagType.Duty]);
        if (anyDrawn)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled(TagSearchText.Trim().Length > 0 ? NoMatchingTagsText : NoTagsText);
    }

    private bool DrawDutyTagSections(IEnumerable<Tag> dutyTags)
    {
        var byDutyType = dutyTags
            .GroupBy(tag => DefaultTagCatalog.DutyType(tag.GameId))
            .OrderBy(group => group.Key.Order);

        var anyDrawn = false;
        foreach (var group in byDutyType)
        {
            anyDrawn |= DrawTagPillSection(group.Key.Name, group.ToList());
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

            MenuTagId = tags[i].Id;
            MenuOpenRequested = true;
        }

        return true;
    }

    private void DrawTagMenu(PlayerView player)
    {
        if (MenuOpenRequested)
        {
            ImGui.OpenPopup(TagMenuPopupId);
            MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(TagMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = Helper.BeginCardPopup(TagMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var tag = ServiceContext.TagService.GetTagById(MenuTagId);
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

        if (!tag.IsDefault && Helper.CardMenuItem(DeleteTagLabel, FontAwesomeIcon.Trash))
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

    private IEnumerable<Tag> ShownTags(PlayerView player, bool hidden) =>
        CurrentTags(player).Where(tag => PlayerTagService.IsHidden(tag, player.TagVisibilities) == hidden && MatchesTagSearch(tag));

    private bool MatchesTagSearch(Tag tag)
    {
        var search = TagSearchText.Trim();
        return search.Length == 0
               || tag.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
               || tag.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static List<Tag> CurrentTags(PlayerView player) =>
        player.AssignedTags
            .Select(tag => ServiceContext.TagService.GetTagById(tag.Id) ?? tag)
            .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void DrawPlayerTagsCombo(PlayerView player)
    {
        var tagOptions = ServiceContext.TagService.GetAllTags()
            .Where(tag => !tag.IsDefault)
            .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
            .Select(tag => new Helper.CheckOption(tag.Id, tag.Name))
            .ToList();
        var assignedIds = player.AssignedTags.Where(tag => !tag.IsDefault).Select(tag => tag.Id).ToList();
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

    private static void AddPlayerTag(PlayerView player, int tagId)
    {
        var tag = ServiceContext.TagService.GetTagById(tagId);
        if (tag == null || player.AssignedTags.Any(assigned => assigned.Id == tagId))
        {
            return;
        }

        PlayerTagService.AssignTag(player.Id, tagId);
        player.AssignedTags.Add(tag);
        player.UnassignedTags.RemoveAll(unassigned => unassigned.Id == tagId);
    }

    private static void RemovePlayerTag(PlayerView player, int tagId)
    {
        var tag = player.AssignedTags.FirstOrDefault(assigned => assigned.Id == tagId);
        if (tag == null)
        {
            return;
        }

        PlayerTagService.UnassignTagFromPlayer(player.Id, tagId);
        player.AssignedTags.Remove(tag);
        player.UnassignedTags.Add(tag);
    }

    #endregion
}
