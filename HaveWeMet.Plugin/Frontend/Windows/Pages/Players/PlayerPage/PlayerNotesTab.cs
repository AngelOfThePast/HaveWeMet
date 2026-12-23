using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class PlayerNotesTab : ScreenBase
{
    #region Fields

    private const int MinNotesLines = 4;
    private const int TagSearchMaxLength = 80;
    private const string TagMenuPopupId = "##PlayerTagMenu";
    private const float TagMenuWidth = 220f;
    private const float HelpSpacing = 4f;
    private string TagSearchText = string.Empty;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private TabSelector Tabs { get; } = new("PlayerNotesTabs");
    private TabSelector TagTabs { get; } = new("PlayerTagTabs");
    private int MenuTagId { get; set; }
    private bool MenuOpenRequested { get; set; }

    #endregion

    #region Constructors

    public PlayerNotesTab(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        var player = this.Presenter.SelectedPlayer;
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
        }
        else
        {
            this.Tabs.Draw(
            [
                new TabOption(Language.Notes, () => DrawNotes(player)),
                new TabOption(Language.Groups, () => DrawGroupsTab(player)),
                new TabOption(Language.Tags, () => this.DrawTagsTab(player)),
            ]);
        }
    }

    private static void DrawNotes(PlayerView player)
    {
        var notes = player.Notes;
        ImGui.PushID("PlayerNotesText");
        var isChanged = WrappingTextBox.Draw(ref notes, Language.NotesHint, MinNotesLines);
        ImGui.PopID();
        if (isChanged)
        {
            player.Notes = notes;
            ServiceContext.PlayerDataService.UpdatePlayerNotes(player.Id, notes);
        }
    }

    private static void DrawGroupsTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(Language.PlayerGroupsTabHelp);
        }

        DrawPlayerGroupsCombo(player);
        DrawGroupPillSection(Language.AddedByYou, player, player.GroupPills.Where(p => p.IsPlayerAdded)
                                                                           .ToList());
        DrawGroupPillSection(Language.Inherited, player, player.GroupPills.Where(p => !p.IsPlayerAdded)
                                                                          .ToList());
    }

    private static void DrawPlayerGroupsCombo(PlayerView player)
    {
        var groupOptions = ServiceContext.GroupService.GetGroups(false)
                                                      .Select(g => new DropdownOption(g.Id, g.Name))
                                                      .ToList();
        var playerAddedIds = player.GroupPills.Where(p => p.IsPlayerAdded)
                                              .Select(p => p.ShownGroup.Id)
                                              .ToList();
        var previousIds = playerAddedIds.ToList();

        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            Dropdown.DrawCheckRow(Language.PlayerGroups, groupOptions, playerAddedIds, Language.PlayerGroupsHelp);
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
            var groupPill = pills[i];
            var pillAction = PillActionFor(groupPill);
            if (i > 0)
            {
                PlaceNextPill(Pill.Width(groupPill.ShownGroup.Name, pillAction != null));
            }

            var style = PillStyle.FromUiColor(PlayerConfigService.GetGroupColor(groupPill.ShownGroup));
            if (Pill.Draw($"##GroupPill{groupPill.ShownGroup.Id}", groupPill.ShownGroup.Name, style, pillAction, groupPill.InheritedSourceText))
            {
                if (groupPill.IsPlayerAdded)
                {
                    RemovePlayerGroup(player, groupPill.ShownGroup.Id);
                }
                else
                {
                    AddPlayerGroup(player, groupPill.ShownGroup.Id);
                }
            }
        }
    }

    private static PillAction? PillActionFor(GroupPillView group_pill)
    {
        if (group_pill.IsPlayerAdded)
        {
            return new PillAction(FontAwesomeIcon.Trash, Language.RemoveFromGroup);
        }

        return group_pill.CanBecomePlayerAdded ? new PillAction(FontAwesomeIcon.Plus, Language.AddToGroupYourself) : null;
    }

    private void DrawTagsTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(Language.PlayerTagsTabHelp);
        }

        this.TagTabs.Draw(
        [
            new TabOption(Language.CustomTags, () => this.DrawCustomTags(player)),
            new TabOption(Language.DefaultTags, () => this.DrawTagList(this.ShownTags(player, false).Where(t => t.IsDefault))),
            new TabOption(Language.HiddenTags, () => this.DrawTagList(this.ShownTags(player, true))),
        ]);
        this.DrawTagMenu(player);
    }

    private void DrawCustomTags(PlayerView player)
    {
        DrawPlayerTagsCombo(player);
        this.DrawTagList(this.ShownTags(player, false).Where(t => !t.IsDefault));
    }

    private static void DrawPlayerTagsCombo(PlayerView player)
    {
        var tagOptions = ServiceContext.TagService.GetAllTags()
                                                  .Where(t => !t.IsDefault)
                                                  .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                                                  .Select(t => new DropdownOption(t.Id, t.Name))
                                                  .ToList();
        var assignedIds = player.AssignedTags.Where(t => !t.IsDefault)
                                             .Select(t => t.Id)
                                             .ToList();
        var previousIds = assignedIds.ToList();

        using (ImRaii.Disabled(tagOptions.Count == 0))
        {
            Dropdown.DrawCheckRow(Language.AddTags, tagOptions, assignedIds, Language.AddTagsHelp);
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

    private void DrawTagList(IEnumerable<Tag> tags)
    {
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.SetNextItemWidth(NewItemInput.FieldWidth * ImGuiHelpers.GlobalScale);
        GlassControls.SearchField("PlayerTagSearch", Language.SearchTagsHint, ref this.TagSearchText, TagSearchMaxLength);

        var tagsByType = tags.ToLookup(t => t.Type);
        if (tagsByType.Count == 0)
        {
            ImGuiHelpers.ScaledDummy(HelpSpacing);
            ImGui.TextDisabled(this.TagSearchText.Trim().Length > 0 ? Language.NoMatchingTags : Language.NoTagsHere);
            return;
        }

        this.DrawTagPillSection(Language.AddedByYou, tagsByType[TagType.Custom].ToList());
        this.DrawTagPillSection(Language.Jobs, tagsByType[TagType.Job].ToList());
        foreach (var dutyTypeTags in tagsByType[TagType.Duty].GroupBy(t => DefaultTagCatalog.DutyType(t.GameId))
                                                             .OrderBy(g => g.Key.Order))
        {
            this.DrawTagPillSection(dutyTypeTags.Key.Name, dutyTypeTags.ToList());
        }
    }

    private void DrawTagPillSection(string heading, List<Tag> tags)
    {
        if (tags.Count == 0)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled($"{heading} ({tags.Count})");
        for (var i = 0; i < tags.Count; i++)
        {
            if (i > 0)
            {
                PlaceNextPill(TagPill.Width(tags[i]));
            }

            if (TagPill.DrawClickable($"##TagPill{tags[i].Id}", tags[i]))
            {
                this.MenuTagId = tags[i].Id;
                this.MenuOpenRequested = true;
            }
        }
    }

    private void DrawTagMenu(PlayerView player)
    {
        if (this.MenuOpenRequested)
        {
            ImGui.OpenPopup(TagMenuPopupId);
            this.MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(TagMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = CardPopup.Begin(TagMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var clickedTag = ServiceContext.TagService.GetTagById(this.MenuTagId);
        if (clickedTag == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        var isHidden = PlayerTagService.IsHidden(clickedTag, player.TagVisibilities);
        if (GlassMenu.Item(isHidden ? Language.Unhide : Language.Hide, isHidden ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash))
        {
            var visibility = PlayerTagService.ToggleHidden(player.Id, clickedTag, player.TagVisibilities);
            if (visibility == TagVisibility.Inherit)
            {
                player.TagVisibilities.Remove(clickedTag.Id);
            }
            else
            {
                player.TagVisibilities[clickedTag.Id] = visibility;
            }
        }

        if (!clickedTag.IsDefault && GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            RemovePlayerTag(player, clickedTag.Id);
        }
    }

    #endregion

    #region Layout

    private static void PlaceNextPill(float pill_width)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < pill_width)
        {
            ImGui.NewLine();
        }
    }

    #endregion

    #region Actions

    private static void AddPlayerGroup(PlayerView player, int group_id)
    {
        var addedGroup = ServiceContext.GroupService.GetGroup(group_id);
        if (addedGroup != null)
        {
            PlayerGroupService.AssignGroupToPlayer(player.Id, group_id, GroupSource.Manual);
            player.MarkGroupPlayerAdded(addedGroup);
        }
    }

    private static void RemovePlayerGroup(PlayerView player, int group_id)
    {
        PlayerGroupService.RemoveSourceFromPlayer(player.Id, group_id, GroupSource.Manual);
        player.UnmarkGroupPlayerAdded(group_id);
    }

    private static void AddPlayerTag(PlayerView player, int tag_id)
    {
        var addedTag = ServiceContext.TagService.GetTagById(tag_id);
        if (addedTag != null)
        {
            PlayerTagService.AssignTag(player.Id, tag_id);
            player.AssignedTags.Add(addedTag);
            player.UnassignedTags.RemoveAll(t => t.Id == tag_id);
        }
    }

    private static void RemovePlayerTag(PlayerView player, int tag_id)
    {
        var removedTag = player.AssignedTags.FirstOrDefault(t => t.Id == tag_id);
        if (removedTag != null)
        {
            PlayerTagService.UnassignTagFromPlayer(player.Id, tag_id);
            player.AssignedTags.Remove(removedTag);
            player.UnassignedTags.Add(removedTag);
        }
    }

    #endregion

    #region Loading

    private IEnumerable<Tag> ShownTags(PlayerView player, bool is_hidden)
    {
        return player.AssignedTags.Select(t => ServiceContext.TagService.GetTagById(t.Id) ?? t)
                                  .Where(t => PlayerTagService.IsHidden(t, player.TagVisibilities) == is_hidden &&
                                              this.MatchesTagSearch(t))
                                  .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase);
    }

    private bool MatchesTagSearch(Tag listed_tag)
    {
        var search = this.TagSearchText.Trim();
        return search.Length == 0 ||
               listed_tag.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               listed_tag.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
