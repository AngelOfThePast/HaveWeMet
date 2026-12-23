using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class PlayerListComponent : ComponentBase
{
    #region Fields

    private const int DebounceTime = 1000;
    private const int MaxSearchLength = 1000;
    private const int CharacterDeleteDelaySeconds = 5;
    private const ImGuiWindowFlags StaticPanelFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    private const long CharacterReloadIntervalMs = 30000;
    private const uint AllDutiesId = 0;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private ConfirmPrompt DeletePrompt { get; } = new("##PlayerListDeletePrompt");

    private static PlayerListFilter[] FilterOrder { get; } =
    [
        PlayerListFilter.AllPlayers,
        PlayerListFilter.CurrentParty,
        PlayerListFilter.PlayersByContentType,
        PlayerListFilter.PlayersBySocialList,
        PlayerListFilter.MarkedPlayers,
        PlayerListFilter.RecentPlayers,
        PlayerListFilter.MostSeenPlayers,
    ];

    private List<Player> SortedCharacters { get; set; } = [];
    private Dictionary<int, string> CharacterNames { get; set; } = [];
    private long CharactersLoadedAt { get; set; }
    private EncounterListComponent EncounterList { get; }
    private SessionListComponent SessionList { get; }
    private SideRailComponent SideRail { get; }
    private ListPager Pager { get; } = new("###PlayerList");
    private float MeasuredHideToggleWidth { get; set; } = 30f;
    private bool PendingFilterUpdate { get; set; }
    private long LastInputTime { get; set; }
    private bool IsSearchDirty { get; set; }

    private bool IsListingAllGroups => this.Config.PlayerListFilter == PlayerListFilter.PlayersByGroup && this.Config.FilterCategoryId == PlayerCacheService.AllFilterId;

    private bool IsAlphabetical => !this.IsListingAllGroups &&
                                   this.Config.PlayerSortOrder == PlayerSortOrder.Alphabetical &&
                                   this.Config.PlayerListFilter != PlayerListFilter.RecentPlayers &&
                                   this.Config.PlayerListFilter != PlayerListFilter.MostSeenPlayers;

    private static bool ShowsHideToggle => SeenMinimum.IsConfigured && SeenMinimum.AppliesToList;

    private float HideToggleReserve => this.MeasuredHideToggleWidth + ImGui.GetStyle().ItemSpacing.X;

    #endregion

    #region Constructors

    public PlayerListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
        this.EncounterList = new EncounterListComponent(presenter);
        this.SessionList = new SessionListComponent(presenter);
        this.SideRail = new SideRailComponent(this.SelectMode, this.OpenSettings);
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        this.SideRail.Draw();
        ImGui.SameLine();

        if (this.Config.PanelType == PanelType.Settings)
        {
            this.Presenter.Settings.DrawNavigation();
            return;
        }

        using var leftPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
        if (!leftPanel.Success)
        {
            return;
        }

        switch (this.Config.MainListMode)
        {
            case MainListMode.Characters:
                this.DrawCharacterList();
                break;
            case MainListMode.Overworld:
                this.SessionList.Draw();
                break;
            case MainListMode.Encounters:
                this.EncounterList.Draw();
                break;
            default:
                this.DrawPlayerList();
                break;
        }
    }

    private void DrawCharacterList()
    {
        using var characterList = ImRaii.Child("###CharacterList", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (characterList.Success)
        {
            foreach (var character in this.YourCharactersByEncounters())
            {
                var isSelected = this.Presenter.SelectedPlayer?.Id == character.Id;
                this.DrawCharacterRow(character, isSelected);

                var menuId = $"###CharacterMenu_{character.Id}";
                GlassMenu.OpenOnRightClick(menuId);
                this.DrawCharacterMenu(menuId, character, isSelected);
            }
        }
    }

    private void DrawCharacterRow(Player character, bool is_selected)
    {
        using var group = ImRaii.Group();
        using var font = Plugin.Fonts.PlayerList.Push();
        if (ImGui.Selectable($"###CharacterSelectable{character.Id}", is_selected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
        {
            this.ToggleOpenPlayer(character, is_selected);
        }

        PlayerNameText.Draw(character, display_name: this.CharacterNames.GetValueOrDefault(character.Id));
    }

    private void DrawCharacterMenu(string menu_id, Player character, bool is_selected)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (!popup.Success)
        {
            return;
        }

        this.DrawOpenOrClose(character, is_selected);
        if (GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(string.Format(Language.DeleteCharacterQuestion, character.Name), () => this.AskToReallyDeleteCharacter(character), CharacterDeleteDelaySeconds);
        }
    }

    private void DrawPlayerList()
    {
        if (!PlayerSearchService.IsValidSearch(this.Config.SearchInput))
        {
            this.Presenter.ClearCache();
            this.DrawControls(0);
            return;
        }

        var hasFinishedTyping = this.IsSearchDirty && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - this.LastInputTime > DebounceTime;
        if (this.PendingFilterUpdate || hasFinishedTyping)
        {
            this.PendingFilterUpdate = false;
            this.IsSearchDirty = false;
            ServiceContext.PlayerCacheService.Resort();
            this.SaveListFilter();
        }

        var playersCount = this.Presenter.GetPlayersCount();
        this.DrawControls(playersCount);
        var scrollTarget = this.Pager.HasPendingScroll ? null : this.Presenter.ConsumeScrollTargetIndex();
        if (scrollTarget != null)
        {
            this.Pager.GoToItem(scrollTarget.Value, this.Config.PlayerListPageSize);
        }

        this.Pager.DrawList(playersCount, this.Config.PlayerListPageSize, this.DrawPlayerRows, this.IsAlphabetical ? this.LettersOnPage : null);
    }

    private void DrawControls(int players_count)
    {
        using (ImRaii.Group())
        {
            if (this.Config.ShowPlayerFilter)
            {
                this.DrawPlayerFilter(players_count);
            }

            if (MarkedPlayerLists.IsMarkList(this.Config.PlayerListFilter))
            {
                this.DrawMarkListFilter();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByMarker)
            {
                this.DrawMarkerFilter();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByGroup)
            {
                this.DrawGroupFilter();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByTag)
            {
                this.DrawTagFilter();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByContentType)
            {
                this.DrawContentFilters();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersBySocialList)
            {
                this.DrawSocialListFilter();
            }

            if (this.Config.ShowSearchBox)
            {
                this.DrawSearchBox();
            }

            // Something to right-click when nothing else is shown.
            if (!this.Config.ShowSearchBox && !this.Config.ShowPlayerFilter)
            {
                ImGuiHelpers.ScaledDummy(new Vector2(this.Config.MainWindowWidth, 5f));
            }
        }

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup("###HaveWeMet_Menu_Popup");
        }

        using var popup = ImRaii.Popup("###HaveWeMet_Menu_Popup", ImGuiWindowFlags.Popup);
        if (!popup.Success)
        {
            return;
        }

        if (ImGui.MenuItem(Language.AddPlayer))
        {
            this.Presenter.TogglePanel(PanelType.AddPlayer);
        }

        if (ImGui.MenuItem(Language.OpenSettings))
        {
            this.OpenSettings();
        }
    }

    private void DrawPlayerFilter(int players_count)
    {
        if (this.Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            if (GlassControls.Button(Language.PartyFinderListing, ImGui.GetContentRegionAvail().X / ImGuiHelpers.GlobalScale))
            {
                this.Presenter.RestoreListFilter();
            }

            Gw.TooltipFor(ImGui.IsItemHovered(), Language.PartyFinderListingHelp);
            return;
        }

        var shownFilter = MarkedPlayerLists.IsMarkList(this.Config.PlayerListFilter) ? PlayerListFilter.MarkedPlayers : this.Config.PlayerListFilter;
        if (!FilterOrder.Contains(shownFilter))
        {
            this.OnPlayerFilterSelect(PlayerListFilter.AllPlayers);
        }

        var filters = FilterOrder.Where(f => f == shownFilter || IsFilterAvailable(f))
                                 .ToList();
        var labels = filters.Select(FilterName)
                            .ToArray();
        var selected = Math.Max(filters.IndexOf(shownFilter), 0);
        if (this.Config.ShowPlayerCountInFilter)
        {
            labels[selected] = $"{labels[selected]} ({players_count.ToString("N0", CultureInfo.CurrentCulture)})";
        }

        if (this.DrawFilterCombo(ref selected, labels) && filters[selected] != shownFilter)
        {
            this.OnPlayerFilterSelect(filters[selected]);
        }
    }

    private bool DrawFilterCombo(ref int selected, string[] labels)
    {
        if (!ShowsHideToggle || this.Config.ShowSearchBox)
        {
            return Dropdown.Draw("###PlayerList_Filter", ref selected, labels);
        }

        ImGui.SetNextItemWidth(-this.HideToggleReserve);
        bool changed;
        using (ImRaii.PushId("###PlayerList_Filter"))
        {
            changed = GlassControls.ComboBox(ref selected, labels);
        }

        ImGui.SameLine();
        this.DrawHideToggle();
        return changed;
    }

    private void DrawHideToggle()
    {
        var isHiding = !SeenMinimum.IsSuspended;
        using (ImRaii.PushId("###PlayerList_HideToggle"))
        {
            if (GlassControls.IconButton(FontAwesomeIcon.Filter, isHiding ? ButtonStyle.Prominent : ButtonStyle.Default, ButtonSize.Regular, isHiding ? Language.HidingPlayersTooltip : Language.ShowingEveryoneTooltip))
            {
                SeenMinimum.IsSuspended = isHiding;
                this.PendingFilterUpdate = true;
            }
        }

        this.MeasuredHideToggleWidth = ImGui.GetItemRectSize().X;
    }

    private void DrawMarkListFilter()
    {
        var usedLists = ServiceContext.PlayerCacheService.GetUsedMarkLists();
        var shownLists = MarkedPlayerLists.Lists.Where(l => l == PlayerListFilter.MarkedPlayers || l == this.Config.PlayerListFilter || usedLists.Contains(l))
                                                .ToList();
        var listIndex = shownLists.IndexOf(this.Config.PlayerListFilter);
        Dropdown.Draw("###PlayerList_MarkListFilter", ref listIndex, shownLists.Select(MarkListName));
        if (shownLists[listIndex] != this.Config.PlayerListFilter)
        {
            this.OnPlayerFilterSelect(shownLists[listIndex]);
        }
    }

    private void DrawMarkerFilter()
    {
        var markerIds = MarkedPlayerLists.UsedMarkerIds()
                                         .Prepend(MarkedPlayerLists.AllMarkersId)
                                         .ToList();
        var labels = markerIds.Select(m => DefaultTagCatalog.Marker((EncounterMarker)m)?.Name ?? Language.AllMarkers);
        var markerIndex = Math.Max(markerIds.IndexOf(this.Config.FilterMarkerId), 0);
        Dropdown.Draw("###PlayerList_MarkerFilter", ref markerIndex, labels);
        if (markerIds[markerIndex] != this.Config.FilterMarkerId)
        {
            this.Config.FilterMarkerId = markerIds[markerIndex];
            this.SaveListFilter();
        }
    }

    private void DrawGroupFilter()
    {
        var groupChoices = ServiceContext.GroupService.GetGroupFilters();
        if (!groupChoices.FilterIds.Contains(this.Config.FilterCategoryId))
        {
            this.Config.FilterCategoryId = 0;
        }

        using var disabled = ImRaii.Disabled(groupChoices.TotalFilters == 0);
        var groupIndex = Math.Max(groupChoices.FilterIds.IndexOf(this.Config.FilterCategoryId), 0);
        if (Dropdown.Draw("###PlayerList_CategoryFilter", ref groupIndex, groupChoices.FilterNames))
        {
            this.Config.FilterCategoryIndex = groupIndex;
            this.Config.FilterCategoryId = groupChoices.FilterIds[groupIndex];
            this.SaveListFilter();
        }
    }

    private void DrawTagFilter()
    {
        var tagChoices = ServiceContext.TagService.GetTagFilters();
        if (!tagChoices.FilterIds.Contains(this.Config.FilterTagId))
        {
            this.Config.FilterTagId = 0;
        }

        using var disabled = ImRaii.Disabled(tagChoices.TotalFilters == 0);
        var tagIndex = Math.Max(tagChoices.FilterIds.IndexOf(this.Config.FilterTagId), 0);
        if (Dropdown.Draw("###PlayerList_TagFilter", ref tagIndex, tagChoices.FilterNames))
        {
            this.Config.FilterTagIndex = tagIndex;
            this.Config.FilterTagId = tagChoices.FilterIds[tagIndex];
            this.SaveListFilter();
        }
    }

    private void DrawContentFilters()
    {
        var categories = ServiceContext.PlayerCacheService.GetContentCategories();
        if (categories.Count == 0)
        {
            return;
        }

        var categoryIndex = Math.Max(categories.IndexOf(this.Config.FilterDutyCategory), 0);
        Dropdown.Draw("###PlayerList_ContentTypeFilter", ref categoryIndex, categories.Select(DutyCategories.Name));
        var category = categories[categoryIndex];
        if (category != this.Config.FilterDutyCategory)
        {
            this.Config.FilterDutyCategory = category;
            this.Config.FilterDutyTerritoryId = AllDutiesId;
            this.SaveListFilter();
        }

        if (DutyCategories.HasSpecificDuties(category))
        {
            var duties = ServiceContext.PlayerCacheService.GetContentDuties(category);
            var dutyIds = duties.Prepend(AllDutiesId)
                                .ToList();
            var labels = duties.Select(PlayerViewMapper.DutyName)
                               .Prepend(Language.AllDuties);
            var dutyIndex = Math.Max(dutyIds.IndexOf(this.Config.FilterDutyTerritoryId), 0);
            Dropdown.Draw("###PlayerList_DutyFilter", ref dutyIndex, labels);
            if (dutyIds[dutyIndex] != this.Config.FilterDutyTerritoryId)
            {
                this.Config.FilterDutyTerritoryId = dutyIds[dutyIndex];
                this.SaveListFilter();
            }
        }
    }

    private void DrawSocialListFilter()
    {
        var listTypes = ServiceContext.PlayerCacheService.GetSocialListTypes()
                                                         .Prepend(SocialListType.None)
                                                         .ToList();
        var labels = listTypes.Select(l => l == SocialListType.None ? Language.AllSocialLists : l.ToName());
        var listIndex = Math.Max(listTypes.IndexOf(this.Config.FilterSocialListType), 0);
        Dropdown.Draw("###PlayerList_SocialListFilter", ref listIndex, labels);
        if (listTypes[listIndex] != this.Config.FilterSocialListType)
        {
            this.Config.FilterSocialListType = listTypes[listIndex];
            this.SaveListFilter();
        }
    }

    private void DrawSearchBox()
    {
        var searchInput = this.Config.SearchInput;
        ImGui.SetNextItemWidth(ShowsHideToggle ? -this.HideToggleReserve : -1);
        var hasSearchChanged = GlassControls.SearchField("###PlayerList_Search", Language.SearchPlayersHint, ref searchInput, MaxSearchLength);
        if (ShowsHideToggle)
        {
            ImGui.SameLine();
            this.DrawHideToggle();
        }

        if (hasSearchChanged)
        {
            this.Search(searchInput);
        }
    }

    private void DrawPlayerRows(int page_start, int players_count)
    {
        if (players_count == 0)
        {
            ImGui.TextUnformatted("");
            return;
        }

        var showsSeparator = this.Config.ShowCategorySeparator && this.IsListingAllGroups;
        using var clipper = new ListClipper(players_count);
        while (clipper.Step())
        {
            this.Pager.ApplyPendingScroll(clipper.ItemsHeight);
            var players = this.Presenter.GetPlayers(page_start + clipper.DisplayStart, page_start + clipper.DisplayEnd);
            if (players.Count == 0)
            {
                ImGui.TextUnformatted("");
            }

            for (var i = 0; i < players.Count; i++)
            {
                using var playerRow = ImRaii.Group();
                if (showsSeparator && i > 0 && players[i].PrimaryGroupId != players[i - 1].PrimaryGroupId)
                {
                    DrawGroupSeparator();
                }

                this.DrawPlayerRow(players[i]);
            }
        }
    }

    private static void DrawGroupSeparator()
    {
        var start = ImGui.GetCursorScreenPos();
        var lineY = start.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
        ImGui.GetWindowDrawList().AddLine(new Vector2(start.X, lineY), new Vector2(start.X + ImGui.GetContentRegionAvail().X, lineY), ImGui.GetColorU32(ImGuiCol.Separator), 1f);
    }

    private void DrawPlayerRow(Player listed_player)
    {
        var isSelected = this.Presenter.SelectedPlayer?.Id == listed_player.Id;
        using (ImRaii.Group())
        {
            using var font = Plugin.Fonts.PlayerList.Push();
            if (ImGui.Selectable($"###PlayerSelectable{listed_player.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
            {
                this.ToggleOpenPlayer(listed_player, isSelected);
            }

            PlayerNameText.Draw(listed_player);
        }

        var menuId = $"###PlayerList_Popup_{listed_player.Id}";
        GlassMenu.OpenOnRightClick(menuId);
        this.DrawPlayerMenu(menuId, listed_player, isSelected);
    }

    private void DrawPlayerMenu(string menu_id, Player clicked_player, bool is_selected)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (!popup.Success)
        {
            return;
        }

        this.DrawOpenOrClose(clicked_player, is_selected);
        if (clicked_player.IsCurrent)
        {
            if (GlassMenu.Item(Language.TargetPlayer, FontAwesomeIcon.Crosshairs))
            {
                Plugin.TargetManager.ToggleTarget(clicked_player.EntityId);
            }

            if (GlassMenu.Item(Language.FocusTargetPlayer, FontAwesomeIcon.Bullseye))
            {
                Plugin.TargetManager.ToggleFocusTarget(clicked_player.EntityId);
            }

            if (GlassMenu.Item(Language.ExaminePlayer, FontAwesomeIcon.Search))
            {
                Plugin.TargetManager.ExamineTarget(clicked_player.EntityId);
            }

            if (GlassMenu.Item(Language.OpenPlayerPlate, FontAwesomeIcon.IdCard))
            {
                Plugin.TargetManager.OpenPlateWindow(clicked_player.EntityId);
            }
        }

        PlayerAssignMenus.Draw(clicked_player);
        if (!clicked_player.IsYourCharacter && GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDeleteOrBatch(string.Format(Language.DeletePlayerQuestion, clicked_player.Name), Language.BatchDeletePlayersNote, () => this.DeletePlayer(clicked_player), () => this.Presenter.OpenBatchDelete(DeletionType.DeletePlayers));
        }
    }

    private void DrawOpenOrClose(Player clicked_player, bool is_selected)
    {
        if (is_selected)
        {
            if (GlassMenu.Item(Language.ClosePlayer, FontAwesomeIcon.Times))
            {
                this.ClosePlayer();
            }
        }
        else if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            this.Presenter.OpenPlayer(clicked_player);
        }
    }

    #endregion

    #region Actions

    private void OpenSettings()
    {
        this.Presenter.RememberOpenItem();
        this.Presenter.ShowPanel(PanelType.Settings);
    }

    private void SelectMode(MainListMode mode)
    {
        var isSameMode = this.Config.MainListMode == mode;
        if (!isSameMode || this.Config.PanelType == PanelType.Settings)
        {
            this.Presenter.RememberOpenItem();
            if (!isSameMode)
            {
                this.Config.MainListMode = mode;
                ServiceContext.ConfigService.SaveConfig(this.Config);
                this.EncounterList.Invalidate();
                this.SessionList.Invalidate();
                this.CharactersLoadedAt = 0;
                this.Presenter.ClearCache();
            }

            this.Presenter.RestoreOpenItem(mode);
        }
    }

    private void OnPlayerFilterSelect(PlayerListFilter player_list_filter)
    {
        this.Config.PlayerListFilter = player_list_filter;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        this.PendingFilterUpdate = true;
    }

    private void SaveListFilter()
    {
        this.Pager.GoToFirstPage();
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.Presenter.ClearCache();
    }

    private void Search(string typed_text)
    {
        if (string.IsNullOrWhiteSpace(typed_text))
        {
            this.Config.SearchInput = string.Empty;
            this.PendingFilterUpdate = true;
            this.Presenter.ClearCache();
        }
        else if (IsValidInput(typed_text))
        {
            this.Config.SearchInput = typed_text;
            this.LastInputTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this.IsSearchDirty = PlayerSearchService.IsValidSearch(typed_text);
            this.PendingFilterUpdate = this.PendingFilterUpdate && this.IsSearchDirty;
        }
    }

    private void ToggleOpenPlayer(Player clicked_player, bool is_selected)
    {
        if (is_selected && this.Config.PanelType == PanelType.Player)
        {
            this.ClosePlayer();
        }
        else
        {
            this.Presenter.OpenPlayer(clicked_player);
        }
    }

    private void ClosePlayer()
    {
        this.Presenter.ClosePlayer();
        this.Presenter.HidePanel();
    }

    private void CloseIfOpen(Player clicked_player)
    {
        if (this.Presenter.SelectedPlayer?.Id == clicked_player.Id)
        {
            this.ClosePlayer();
        }
    }

    private void DeletePlayer(Player player_to_delete)
    {
        this.CloseIfOpen(player_to_delete);
        ServiceContext.PlayerDataService.DeletePlayer(player_to_delete.Id);
    }

    private void AskToReallyDeleteCharacter(Player character)
    {
        this.DeletePrompt.AskToDelete(string.Format(Language.ReallyDeleteCharacterQuestion, character.Name), () => this.DeleteCharacter(character), CharacterDeleteDelaySeconds);
    }

    private void DeleteCharacter(Player character)
    {
        this.CloseIfOpen(character);
        LocalPlayerService.DeleteYourCharacter(character);
        this.CharactersLoadedAt = 0;
    }

    #endregion

    #region Loading

    private string? LettersOnPage(int page_start, int page_end)
    {
        return LetterRange.Of(this.Presenter.GetPlayers(page_start, page_end)
                                            .Select(p => p.Name)
                                            .ToList());
    }

    private static string FilterName(PlayerListFilter filter)
    {
        return filter switch
        {
            PlayerListFilter.CurrentParty => Language.CurrentParty,
            PlayerListFilter.RecentPlayers => Language.RecentlySeen,
            PlayerListFilter.MostSeenPlayers => Language.MostSeen,
            PlayerListFilter.MarkedPlayers => Language.MarkedPlayers,
            PlayerListFilter.PlayersByContentType => Language.PlayersByContentType,
            PlayerListFilter.PlayersBySocialList => Language.PlayersBySocialList,
            _ => Language.AllPlayers,
        };
    }

    private static string MarkListName(PlayerListFilter mark_list)
    {
        return mark_list switch
        {
            PlayerListFilter.PlayersByTag => Language.Tags,
            PlayerListFilter.PlayersByGroup => Language.Groups,
            PlayerListFilter.PlayersByMarker => Language.Markers,
            PlayerListFilter.PlayersWithNotes => Language.WithNotes,
            PlayerListFilter.PinnedPlayers => Language.PinnedRuns,
            PlayerListFilter.FavoriteRunPlayers => Language.FavoriteRuns,
            PlayerListFilter.HatedRunPlayers => Language.HatedRuns,
            _ => Language.AllMarks,
        };
    }

    private static bool IsFilterAvailable(PlayerListFilter filter)
    {
        return filter switch
        {
            PlayerListFilter.RecentPlayers => ServiceContext.ConfigService.GetConfig().PlayerSortOrder != PlayerSortOrder.Recent,
            PlayerListFilter.MostSeenPlayers => ServiceContext.ConfigService.GetConfig().PlayerSortOrder != PlayerSortOrder.MostSeen,
            PlayerListFilter.CurrentParty => PartyRoster.ReadCurrentContentIds().Count > 1,
            PlayerListFilter.MarkedPlayers => ServiceContext.PlayerCacheService.GetUsedMarkLists().Count > 0,
            PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentCategories().Count > 0,
            PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListTypes().Count > 0,
            _ => true,
        };
    }

    private static bool IsValidInput(string typed_text)
    {
        var colonIndex = typed_text.IndexOf(':');
        var textBeforeColon = colonIndex == -1 ? typed_text : typed_text[..colonIndex];
        return colonIndex != typed_text.Length - 1 &&
               !textBeforeColon.Contains('!') &&
               !textBeforeColon.Contains('*');
    }

    private List<Player> YourCharactersByEncounters()
    {
        if (this.CharactersLoadedAt != 0 && Environment.TickCount64 - this.CharactersLoadedAt < CharacterReloadIntervalMs)
        {
            return this.SortedCharacters;
        }

        var encounterCounts = EncounterService.GetDutyCountsByCharacter();
        this.SortedCharacters = ServiceContext.PlayerCacheService.GetYourCharacters()
                                                                 .OrderByDescending(c => encounterCounts.GetValueOrDefault(c.ContentId))
                                                                 .ToList();
        this.CharacterNames = this.SortedCharacters.ToDictionary(c => c.Id, CharacterName);
        this.CharactersLoadedAt = Environment.TickCount64;
        return this.SortedCharacters;
    }

    private static string CharacterName(Player character)
    {
        var displayName = LocalPlayerService.CharacterDisplayName(character.ContentId);
        return displayName.Length > 0 ? displayName : character.Name;
    }

    #endregion
}
