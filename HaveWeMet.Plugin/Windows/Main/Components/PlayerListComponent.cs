using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class PlayerListComponent : ViewComponent
{
    #region Fields

    private const int DebounceTime = 1000;
    private readonly IMainPresenter Presenter;
    private const string DeletePlayerQuestion = "Delete player {0}?";
    private const int CharacterDeleteDelaySeconds = 5;
    private const string DeleteCharacterQuestion = "Delete {0}? This deletes the character and every encounter played on them, for everyone who was in them.";
    private const string ReallyDeleteCharacterQuestion = "Are you sure? Most of what Have We Met? knows comes through your characters, so deleting {0} loses everything you saw and recorded on them. This can't be undone.";
    private readonly ConfirmPrompt DeletePrompt = new("##PlayerListDeletePrompt");
    private const ImGuiWindowFlags StaticPanelFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    private const long CharacterReloadIntervalMs = 30000;
    private const string HidingTooltip = "Hiding players by your list filters in Settings. Click to show everyone.";
    private const string ShowingEveryoneTooltip = "Showing everyone. Click to hide players by your list filters again.";
    private const string ListingFilterLabel = "Party Finder listing";
    private const string ListingFilterHelp = "Showing the players in the Party Finder listing you opened. Click to go back to your list.";
    private const string AllDutiesLabel = "All duties";
    private const string AllSocialListsLabel = "All social lists";
    private const uint AllDutiesId = 0;
    private static readonly PlayerListFilter[] FilterOrder =
    [
        PlayerListFilter.AllPlayers,
        PlayerListFilter.CurrentParty,
        PlayerListFilter.PlayersByContentType,
        PlayerListFilter.PlayersBySocialList,
        PlayerListFilter.MarkedPlayers,
        PlayerListFilter.RecentPlayers,
        PlayerListFilter.MostSeenPlayers,
    ];
    private static readonly Dictionary<PlayerListFilter, string> FilterLabels = new()
    {
        [PlayerListFilter.AllPlayers] = "All Players",
        [PlayerListFilter.CurrentParty] = "Current Party",
        [PlayerListFilter.RecentPlayers] = "Recently Seen",
        [PlayerListFilter.MostSeenPlayers] = "Most Seen",
        [PlayerListFilter.MarkedPlayers] = "Marked Players",
        [PlayerListFilter.PlayersByContentType] = "Players by Content Type",
        [PlayerListFilter.PlayersBySocialList] = "Players by Social List",
    };
    private const string AllMarkersLabel = "All markers";
    private static readonly Dictionary<PlayerListFilter, string> MarkListLabels = new()
    {
        [PlayerListFilter.MarkedPlayers] = "All marks",
        [PlayerListFilter.PlayersByTag] = "Tags",
        [PlayerListFilter.PlayersByCategory] = "Groups",
        [PlayerListFilter.PlayersByMarker] = "Markers",
        [PlayerListFilter.PlayersWithNotes] = "With notes",
        [PlayerListFilter.PinnedPlayers] = "Pinned runs",
        [PlayerListFilter.FavoriteRunPlayers] = "Favorite runs",
        [PlayerListFilter.HatedRunPlayers] = "Hated runs",
    };
    private List<Player> SortedCharacters = [];
    private Dictionary<int, string> CharacterNames = [];
    private long CharactersLoadedAt;
    private readonly EncounterListComponent EncounterListComponent;
    private readonly SessionListComponent SessionListComponent;
    private readonly SideRailComponent SideRail;
    private readonly ListPager Pager = new("###PlayerList");
    private float MeasuredHideToggleWidth = 30f;
    private bool PendingFilterUpdate;
    private long LastInputTime;
    private bool IsSearchDirty;

    #endregion

    #region Properties

    private bool IsListingAllGroups =>
        this.Config.PlayerListFilter == PlayerListFilter.PlayersByCategory &&
        this.Config.FilterCategoryId == PlayerCacheService.AllFilterId;

    private bool IsAlphabetical =>
        !this.IsListingAllGroups &&
        this.Config.PlayerSortOrder == PlayerSortOrder.Alphabetical &&
        this.Config.PlayerListFilter is not (PlayerListFilter.RecentPlayers or PlayerListFilter.MostSeenPlayers);

    private static bool ShowsHideToggle => PlayerListHiding.IsConfigured &&
                                           PlayerListHiding.AppliesToList;

    private float HideToggleReserve => this.MeasuredHideToggleWidth + ImGui.GetStyle().ItemSpacing.X;

    #endregion

    #region Constructors

    public PlayerListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
        this.EncounterListComponent = new EncounterListComponent(presenter);
        this.SessionListComponent = new SessionListComponent(presenter);
        this.SideRail = new SideRailComponent(this.SelectMode, this.OpenSettings);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        this.SideRail.Draw();
        ImGui.SameLine();
        this.DrawList();
    }

    private void DrawList()
    {
        if (this.Config.PanelType == PanelType.Settings)
        {
            this.Presenter.Settings.DrawNavigation();
            return;
        }

        if (this.Config.MainListMode == MainListMode.Characters)
        {
            using var characterPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (!characterPanel.Success)
            {
                return;
            }

            using var characterList = ImRaii.Child("###CharacterList", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (characterList.Success)
            {
                this.DrawYourCharacters();
            }

            return;
        }

        if (this.Config.MainListMode is MainListMode.Encounters or MainListMode.Overworld)
        {
            using var encounterPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (!encounterPanel.Success)
            {
                return;
            }

            if (this.Config.MainListMode == MainListMode.Overworld)
            {
                this.SessionListComponent.Draw();
            }
            else
            {
                this.EncounterListComponent.Draw();
            }

            return;
        }

        if (!PlayerSearchService.IsValidSearch(this.Config.SearchInput))
        {
            this.Presenter.ClearCache();

            using var leftChild = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (leftChild.Success)
            {
                this.DrawControls(0);
            }

            return;
        }

        if (this.PendingFilterUpdate ||
            (this.IsSearchDirty &&
             DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - this.LastInputTime > DebounceTime))
        {
            this.PendingFilterUpdate = false;
            this.IsSearchDirty = false;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            ServiceContext.PlayerCacheService.Resort();
            this.Presenter.ClearCache();
            this.Pager.GoToFirstPage();
        }

        var playersCount = this.Presenter.GetPlayersCount();

        using var panelChild = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
        if (!panelChild.Success)
        {
            return;
        }

        this.DrawControls(playersCount);
        this.TakePendingScrollTarget();
        this.Pager.DrawList(playersCount, this.Config.PlayerListPageSize, this.DrawPlayerRows, this.IsAlphabetical ? this.LettersOnPage : null);
    }

    private string? LettersOnPage(int page_start, int page_end)
    {
        return LetterRange.Of(this.Presenter.GetPlayers(page_start, page_end).Select(p => p.Name)
                                                                             .ToList());
    }

    private void DrawPlayerRows(int page_start, int players_count)
    {
        if (players_count == 0)
        {
            ImGui.TextUnformatted("");
            return;
        }

        var showsSeparator = this.Config.ShowCategorySeparator &&
                             this.IsListingAllGroups;
        using var clipper = new ListClipper(players_count);
        while (clipper.Step())
        {
            this.Pager.ApplyPendingScroll(clipper.ItemsHeight);
            var players = this.Presenter.GetPlayers(page_start + clipper.DisplayStart, page_start + clipper.DisplayEnd);
            var anyPlayerDrawn = false;

            for (var i = 0; i < players.Count; i++)
            {
                using var group = ImRaii.Group();

                var player = players[i];
                // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                if (player != null)
                {
                    if (showsSeparator &&
                        i > 0 &&
                        player.PrimaryCategoryId != players[i - 1].PrimaryCategoryId)
                    {
                        DrawCategorySeparator();
                    }

                    this.DrawPlayer(player);
                    anyPlayerDrawn = true;
                }
            }

            if (!anyPlayerDrawn)
            {
                ImGui.TextUnformatted("");
            }
        }
    }

    private static void DrawCategorySeparator()
    {
        var start = ImGui.GetCursorScreenPos();
        var lineY = start.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
        var end = new Vector2(start.X + ImGui.GetContentRegionAvail().X, lineY);
        ImGui.GetWindowDrawList().AddLine(new Vector2(start.X, lineY), end, ImGui.GetColorU32(ImGuiCol.Separator), 1f);
    }

    private void TakePendingScrollTarget()
    {
        if (!this.Pager.HasPendingScroll &&
            this.Presenter.ConsumeScrollTargetIndex() is { } target)
        {
            this.Pager.GoToItem(target, this.Config.PlayerListPageSize);
        }
    }

    private void OpenSettings()
    {
        this.Presenter.RememberOpenItem();
        this.Presenter.ShowPanel(PanelType.Settings);
    }

    private void SelectMode(MainListMode mode)
    {
        var isSameMode = this.Config.MainListMode == mode;
        if (isSameMode &&
            this.Config.PanelType != PanelType.Settings)
        {
            return;
        }

        this.Presenter.RememberOpenItem();
        if (!isSameMode)
        {
            this.SwitchMode(mode);
        }

        this.Presenter.RestoreOpenItem(mode);
    }

    private void SwitchMode(MainListMode mode)
    {
        this.Config.MainListMode = mode;
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.EncounterListComponent.Invalidate();
        this.SessionListComponent.Invalidate();
        this.CharactersLoadedAt = 0;
        this.Presenter.ClearCache();
    }

    private void OnPlayerFilterSelect(PlayerListFilter player_list_filter)
    {
        this.Config.PlayerListFilter = player_list_filter;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        this.PendingFilterUpdate = true;
    }

    private void DrawPlayerFilter(int players_count)
    {
        if (this.Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            this.DrawListingFilter();
            return;
        }

        var current = PlayerMarks.IsMarkList(this.Config.PlayerListFilter) ? PlayerListFilter.MarkedPlayers : this.Config.PlayerListFilter;
        if (!FilterLabels.ContainsKey(current))
        {
            this.OnPlayerFilterSelect(PlayerListFilter.AllPlayers);
        }

        var filters = FilterOrder.Where(f => f == current ||
                                             IsFilterAvailable(f))
                                 .ToList();
        var labels = filters.Select(f => FilterLabels[f])
                            .ToArray();
        var selected = Math.Max(filters.IndexOf(current), 0);
        if (this.Config.ShowPlayerCountInFilter)
        {
            labels[selected] = $"{labels[selected]} ({players_count.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)})";
        }

        if (this.DrawFilterCombo(ref selected, labels) &&
            filters[selected] != current)
        {
            this.OnPlayerFilterSelect(filters[selected]);
        }
    }

    private bool DrawFilterCombo(ref int selected, string[] labels)
    {
        if (!ShowsHideToggle ||
            this.Config.ShowSearchBox)
        {
            return Helper.PlainCombo("###PlayerList_Filter", ref selected, labels);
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
        var isHiding = !PlayerListHiding.IsSuspended;
        var style = isHiding ? ButtonStyle.Prominent : ButtonStyle.Default;
        var tooltip = isHiding ? HidingTooltip : ShowingEveryoneTooltip;
        bool clicked;
        using (ImRaii.PushId("###PlayerList_HideToggle"))
        {
            clicked = GlassControls.IconButton(FontAwesomeIcon.Filter, style, ButtonSize.Regular, tooltip);
        }

        this.MeasuredHideToggleWidth = ImGui.GetItemRectSize().X;
        if (!clicked)
        {
            return;
        }

        PlayerListHiding.IsSuspended = isHiding;
        this.PendingFilterUpdate = true;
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

    private void DrawListingFilter()
    {
        if (GlassControls.Button(ListingFilterLabel, ImGui.GetContentRegionAvail().X / ImGuiHelpers.GlobalScale))
        {
            this.Presenter.RestoreListFilter();
        }

        Gw.TooltipFor(ImGui.IsItemHovered(), ListingFilterHelp);
    }

    private void DrawContentFilters()
    {
        var categories = ServiceContext.PlayerCacheService.GetContentCategories();
        if (categories.Count == 0)
        {
            return;
        }

        var categoryIndex = Math.Max(categories.IndexOf(this.Config.FilterDutyCategory), 0);
        Helper.PlainCombo("###PlayerList_ContentTypeFilter", ref categoryIndex, categories.Select(DutyCategories.Name));
        var category = categories[categoryIndex];
        if (category != this.Config.FilterDutyCategory)
        {
            this.Config.FilterDutyCategory = category;
            this.Config.FilterDutyTerritoryId = AllDutiesId;
            this.SaveListFilter();
        }

        if (DutyCategories.HasSpecificDuties(category))
        {
            this.DrawDutyFilter(category);
        }
    }

    private void DrawDutyFilter(DutyCategory category)
    {
        var duties = ServiceContext.PlayerCacheService.GetContentDuties(category);
        var dutyIds = duties.Prepend(AllDutiesId)
                            .ToList();
        var labels = duties.Select(PlayerViewMapper.DutyName)
                           .Prepend(AllDutiesLabel);
        var dutyIndex = Math.Max(dutyIds.IndexOf(this.Config.FilterDutyTerritoryId), 0);
        Helper.PlainCombo("###PlayerList_DutyFilter", ref dutyIndex, labels);
        if (dutyIds[dutyIndex] == this.Config.FilterDutyTerritoryId)
        {
            return;
        }

        this.Config.FilterDutyTerritoryId = dutyIds[dutyIndex];
        this.SaveListFilter();
    }

    private void DrawSocialListFilter()
    {
        var listTypes = ServiceContext.PlayerCacheService.GetSocialListTypes().Prepend(SocialListType.None)
                                                                              .ToList();
        var labels = listTypes.Select(l => l == SocialListType.None ? AllSocialListsLabel : l.ToLocalizedString());
        var listIndex = Math.Max(listTypes.IndexOf(this.Config.FilterSocialListType), 0);
        Helper.PlainCombo("###PlayerList_SocialListFilter", ref listIndex, labels);
        if (listTypes[listIndex] == this.Config.FilterSocialListType)
        {
            return;
        }

        this.Config.FilterSocialListType = listTypes[listIndex];
        this.SaveListFilter();
    }

    private void DrawMarkListFilter()
    {
        var usedLists = ServiceContext.PlayerCacheService.GetUsedMarkLists();
        var lists = PlayerMarks.Lists.Where(l => l is PlayerListFilter.MarkedPlayers ||
                                                 l == this.Config.PlayerListFilter ||
                                                 usedLists.Contains(l))
                                     .ToList();
        var listIndex = lists.IndexOf(this.Config.PlayerListFilter);
        Helper.PlainCombo("###PlayerList_MarkListFilter", ref listIndex, lists.Select(l => MarkListLabels[l]));
        if (lists[listIndex] != this.Config.PlayerListFilter)
        {
            this.OnPlayerFilterSelect(lists[listIndex]);
        }
    }

    private void DrawMarkerFilter()
    {
        var markerIds = PlayerMarks.UsedMarkerIds().Prepend(PlayerMarks.AllMarkersId)
                                                   .ToList();
        var labels = markerIds.Select(m => DefaultTagCatalog.Marker((EncounterMarker)m)?.Name ?? AllMarkersLabel);
        var markerIndex = Math.Max(markerIds.IndexOf(this.Config.FilterMarkerId), 0);
        Helper.PlainCombo("###PlayerList_MarkerFilter", ref markerIndex, labels);
        if (markerIds[markerIndex] == this.Config.FilterMarkerId)
        {
            return;
        }

        this.Config.FilterMarkerId = markerIds[markerIndex];
        this.SaveListFilter();
    }

    private void SaveListFilter()
    {
        this.Pager.GoToFirstPage();
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.Presenter.ClearCache();
    }

    private void DrawControls(int players_count)
    {
        using (ImRaii.Group())
        {
            if (this.Config.ShowPlayerFilter)
            {
                this.DrawPlayerFilter(players_count);
            }

            if (PlayerMarks.IsMarkList(this.Config.PlayerListFilter))
            {
                this.DrawMarkListFilter();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByMarker)
            {
                this.DrawMarkerFilter();
            }

            // Category Filter
            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByCategory)
            {
                var categoryFilters = ServiceContext.CategoryService.GetCategoryFilters();
                if (!categoryFilters.FilterIds.Contains(this.Config.FilterCategoryId))
                {
                    this.Config.FilterCategoryId = 0;
                }

                using var disabled = ImRaii.Disabled(categoryFilters.TotalFilters == 0);

                var filterCategoryIndex = Math.Max(categoryFilters.FilterIds.IndexOf(this.Config.FilterCategoryId), 0);
                if (Helper.PlainCombo("###PlayerList_CategoryFilter", ref filterCategoryIndex, categoryFilters.FilterNames))
                {
                    this.Config.FilterCategoryIndex = filterCategoryIndex;
                    this.Config.FilterCategoryId = categoryFilters.FilterIds[this.Config.FilterCategoryIndex];
                    ServiceContext.ConfigService.SaveConfig(this.Config);
                    this.Presenter.ClearCache();
                }
            }

            // Tag Filter
            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByTag)
            {
                var tagFilters = ServiceContext.TagService.GetTagFilters();
                if (!tagFilters.FilterIds.Contains(this.Config.FilterTagId))
                {
                    this.Config.FilterTagId = 0;
                }

                using var disabled = ImRaii.Disabled(tagFilters.TotalFilters == 0);

                var filterTagIndex = Math.Max(tagFilters.FilterIds.IndexOf(this.Config.FilterTagId), 0);
                if (Helper.PlainCombo("###PlayerList_TagFilter", ref filterTagIndex, tagFilters.FilterNames))
                {
                    this.Config.FilterTagIndex = filterTagIndex;
                    this.Config.FilterTagId = tagFilters.FilterIds[this.Config.FilterTagIndex];
                    ServiceContext.ConfigService.SaveConfig(this.Config);
                    this.Presenter.ClearCache();
                }
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersByContentType)
            {
                this.DrawContentFilters();
            }

            if (this.Config.PlayerListFilter == PlayerListFilter.PlayersBySocialList)
            {
                this.DrawSocialListFilter();
            }

            // Search Box
            if (this.Config.ShowSearchBox)
            {
                var searchInput = this.Config.SearchInput;

                ImGui.SetNextItemWidth(ShowsHideToggle ? -this.HideToggleReserve : -1);
                var searchChanged = Helper.GlassSearch("###PlayerList_Search", Language.SearchPlayersHint, ref searchInput, 1000);
                if (ShowsHideToggle)
                {
                    ImGui.SameLine();
                    this.DrawHideToggle();
                }

                if (searchChanged)
                {
                    // Reset logic for empty input
                    if (string.IsNullOrWhiteSpace(searchInput))
                    {
                        this.Config.SearchInput = string.Empty;
                        this.IsSearchDirty = true;
                        this.PendingFilterUpdate = true;
                        this.Presenter.ClearCache();
                    }
                    else if (IsValidInput(searchInput))
                    {
                        this.Config.SearchInput = searchInput;
                        this.LastInputTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                        if (PlayerSearchService.IsValidSearch(this.Config.SearchInput))
                        {
                            this.IsSearchDirty = true;
                        }
                        else
                        {
                            this.IsSearchDirty = false;
                            this.PendingFilterUpdate = false;
                        }
                    }
                }

                if (this.IsSearchDirty &&
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - this.LastInputTime > DebounceTime)
                {
                    this.IsSearchDirty = false;
                    this.PendingFilterUpdate = true;
                }
            }

            // Dummy spacing if nothing available so can still open menu
            if (this.Config is { ShowSearchBox: false, ShowPlayerFilter: false })
            {
                ImGuiHelpers.ScaledDummy(new Vector2(this.Config.MainWindowWidth, 5f));
            }
        }

        // Open config popup on right click
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup("###HaveWeMet_Menu_Popup");
        }

        // Config menu popup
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

    private static bool IsValidInput(string input)
    {
        var colonIndex = input.IndexOf(':');
        if (colonIndex == input.Length - 1)
        {
            return false;
        }

        if (colonIndex == -1)
        {
            return !input.Contains('!') &&
                   !input.Contains('*');
        }

        for (var i = 0; i < colonIndex; i++)
        {
            if (input[i] == '!' ||
                input[i] == '*')
            {
                return false;
            }
        }

        return true;
    }

    private void DrawYourCharacters()
    {
        foreach (var character in this.YourCharactersByEncounters())
        {
            var isSelected = this.Presenter.GetSelectedPlayer()?.Id == character.Id;
            this.DrawCharacterRow(character, isSelected);

            var menuId = $"###CharacterMenu_{character.Id}";
            GlassMenu.OpenOnRightClick(menuId);
            this.DrawCharacterMenu(menuId, character, isSelected);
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
            this.DeletePrompt.AskToDelete(string.Format(DeleteCharacterQuestion, character.Name), () => this.AskToReallyDeleteCharacter(character), CharacterDeleteDelaySeconds);
        }
    }

    private void AskToReallyDeleteCharacter(Player character) =>
        this.DeletePrompt.AskToDelete(string.Format(ReallyDeleteCharacterQuestion, character.Name), () => this.DeleteCharacter(character), CharacterDeleteDelaySeconds);

    private void DeleteCharacter(Player character)
    {
        this.CloseIfOpen(character);
        LocalPlayerService.DeleteYourCharacter(character);
        this.CharactersLoadedAt = 0;
    }

    private List<Player> YourCharactersByEncounters()
    {
        var isFresh = this.CharactersLoadedAt != 0 &&
                      Environment.TickCount64 - this.CharactersLoadedAt < CharacterReloadIntervalMs;
        if (isFresh)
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

    private void ToggleOpenPlayer(Player player, bool is_selected)
    {
        if (is_selected &&
            this.Config.PanelType == PanelType.Player)
        {
            this.Presenter.ClosePlayer();
            this.Presenter.HidePanel();
            return;
        }

        this.Presenter.SelectPlayer(player);
        this.Presenter.ShowPanel(PanelType.Player);
    }

    private void DrawPlayer(Player player)
    {
        bool isSelected;
        using (ImRaii.Group())
        {
            using var font = Plugin.Fonts.PlayerList.Push();
            isSelected = this.Presenter.GetSelectedPlayer()?.Id == player.Id;
            if (ImGui.Selectable($"###PlayerSelectable{player.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
            {
                this.ToggleOpenPlayer(player, isSelected);
            }

            PlayerNameText.Draw(player);
        }

        var menuId = $"###PlayerList_Popup_{player.Id}";
        GlassMenu.OpenOnRightClick(menuId);
        this.DrawPlayerMenu(menuId, player, isSelected);
    }

    private void DrawPlayerMenu(string menu_id, Player player, bool is_selected)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (!popup.Success)
        {
            return;
        }

        this.DrawOpenOrClose(player, is_selected);
        if (player.IsCurrent)
        {
            DrawTargetItems(player);
        }

        PlayerAssignMenus.Draw(player);
        if (!player.IsYourCharacter &&
            GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDeleteOrBatch(string.Format(DeletePlayerQuestion, player.Name), ConfirmPrompt.PlayersName, () => this.DeletePlayer(player), () => this.Presenter.OpenBatchDelete(DataActionType.DeletePlayers));
        }
    }

    private void CloseIfOpen(Player player)
    {
        if (this.Presenter.GetSelectedPlayer()?.Id != player.Id)
        {
            return;
        }

        this.Presenter.ClosePlayer();
        this.Presenter.HidePanel();
    }

    private void DeletePlayer(Player player)
    {
        this.CloseIfOpen(player);
        ServiceContext.PlayerDataService.DeletePlayer(player.Id);
    }

    private void DrawOpenOrClose(Player player, bool is_selected)
    {
        if (is_selected)
        {
            if (!GlassMenu.Item(Language.ClosePlayer, FontAwesomeIcon.Times))
            {
                return;
            }

            this.Presenter.ClosePlayer();
            this.Presenter.HidePanel();
            return;
        }

        if (!GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            return;
        }

        this.Presenter.SelectPlayer(player);
        this.Presenter.ShowPanel(PanelType.Player);
    }

    private static void DrawTargetItems(Player player)
    {
        if (GlassMenu.Item(Language.TargetPlayer, FontAwesomeIcon.Crosshairs))
        {
            Plugin.TargetManager.SetTarget(player.EntityId);
        }

        if (GlassMenu.Item(Language.FocusTargetPlayer, FontAwesomeIcon.Bullseye))
        {
            Plugin.TargetManager.SetFocusTarget(player.EntityId);
        }

        if (GlassMenu.Item(Language.ExaminePlayer, FontAwesomeIcon.Search))
        {
            Plugin.TargetManager.ExamineTarget(player.EntityId);
        }

        if (GlassMenu.Item(Language.OpenPlayerPlate, FontAwesomeIcon.IdCard))
        {
            Plugin.TargetManager.OpenPlateWindow(player.EntityId);
        }
    }

    #endregion
}
