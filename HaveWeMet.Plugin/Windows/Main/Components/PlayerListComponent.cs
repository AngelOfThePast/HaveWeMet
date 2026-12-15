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
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels.Mappers;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerListComponent : ViewComponent
{
    private const int DebounceTime = 1000;
    private readonly IMainPresenter Presenter;
    private const string DeletePlayerQuestion = "Delete player {0}?";
    private const int CharacterDeleteDelaySeconds = 5;
    private const string DeleteCharacterQuestion = "Delete {0}? This deletes the character and every encounter played on them, for everyone who was in them.";
    private const string ReallyDeleteCharacterQuestion = "Are you sure? Most of what Have We Met? knows comes through your characters, so deleting {0} loses everything you saw and recorded on them. This can't be undone.";
    private readonly ConfirmPrompt DeletePrompt = new("##PlayerListDeletePrompt");
    private const ImGuiWindowFlags StaticPanelFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    private const long CharacterReloadIntervalMs = 30000;
    private const string FirstPageTooltip = "First page";
    private const string PreviousPageTooltip = "Previous page";
    private const string NextPageTooltip = "Next page";
    private const string LastPageTooltip = "Last page";
    private const string PageListId = "###PlayerListPageList";
    private const float MaxPageListHeight = 300f;
    private const string HidingTooltip = "Hiding players by your list filters in Settings. Click to show everyone.";
    private const string ShowingEveryoneTooltip = "Showing everyone. Click to hide players by your list filters again.";
    private const float PagerHeightGuess = 1.5f;
    private const string ListingFilterLabel = "Party Finder listing";
    private const string ListingFilterHelp = "Showing the players in the Party Finder listing you opened. Click to go back to your list.";
    private const string AllDutiesLabel = "All duties";
    private const string AllSocialListsLabel = "All social lists";
    private const uint AllDutiesId = 0;
    private static readonly PlayerListFilter[] FilterOrder =
    [
        PlayerListFilter.AllPlayers,
        PlayerListFilter.CurrentParty,
        PlayerListFilter.RecentPlayers,
        PlayerListFilter.MostSeenPlayers,
        PlayerListFilter.PlayersByContentType,
        PlayerListFilter.PlayersBySocialList,
        PlayerListFilter.PlayersByCategory,
        PlayerListFilter.PlayersByTag,
    ];
    private static readonly Dictionary<PlayerListFilter, string> FilterLabels = new()
    {
        [PlayerListFilter.AllPlayers] = "All Players",
        [PlayerListFilter.CurrentParty] = "Current Party",
        [PlayerListFilter.RecentPlayers] = "Recently Seen",
        [PlayerListFilter.MostSeenPlayers] = "Most Seen",
        [PlayerListFilter.PlayersByCategory] = "Players by Group",
        [PlayerListFilter.PlayersByTag] = "Players by Tag",
        [PlayerListFilter.PlayersByContentType] = "Players by Content Type",
        [PlayerListFilter.PlayersBySocialList] = "Players by Social List",
    };
    private List<Player> SortedCharacters = [];
    private Dictionary<int, string> CharacterNames = [];
    private long CharactersLoadedAt;

    private readonly EncounterListComponent EncounterListComponent;
    private readonly SessionListComponent SessionListComponent;
    private readonly SideRailComponent SideRail;
    private int? PendingScrollIndex;
    private int PageIndex;
    private float MeasuredPagerHeight;
    private bool IsPageListOpening;
    private float MeasuredHideToggleWidth = 30f;
    private float MeasuredPageRowHeight;
    private bool PendingFilterUpdate;
    private long LastInputTime;
    private bool IsSearchDirty;

    public PlayerListComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
        EncounterListComponent = new EncounterListComponent(presenter);
        SessionListComponent = new SessionListComponent(presenter);
        SideRail = new SideRailComponent(SelectMode, OpenSettings);
    }

    public override void Draw()
    {
        DeletePrompt.Draw();
        SideRail.Draw();
        ImGui.SameLine();
        DrawList();
    }

    private void DrawList()
    {
        if (Config.PanelType == PanelType.Settings)
        {
            Presenter.Settings.DrawNavigation();
            return;
        }

        if (Config.MainListMode == MainListMode.Characters)
        {
            using var characterPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (!characterPanel.Success)
                return;

            using var characterList = ImRaii.Child("###CharacterList", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (characterList.Success)
                DrawYourCharacters();

            return;
        }

        if (Config.MainListMode is MainListMode.Encounters or MainListMode.Overworld)
        {
            using var encounterPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (!encounterPanel.Success)
                return;

            if (Config.MainListMode == MainListMode.Overworld)
                SessionListComponent.Draw();
            else
                EncounterListComponent.Draw();
            return;
        }

        if (!PlayerSearchService.IsValidSearch(Config.SearchInput))
        {
            Presenter.ClearCache();

            using var leftChild = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (leftChild.Success)
                DrawControls(0);

            return;
        }

        if (PendingFilterUpdate || (IsSearchDirty && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - LastInputTime > DebounceTime))
        {
            PendingFilterUpdate = false;
            IsSearchDirty = false;
            ServiceContext.ConfigService.SaveConfig(Config);
            ServiceContext.PlayerCacheService.Resort();
            Presenter.ClearCache();
            PageIndex = 0;
        }

        var playersCount = Presenter.GetPlayersCount();

        using var panelChild = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
        if (!panelChild.Success)
            return;

        DrawControls(playersCount);
        TakePendingScrollTarget();
        var pageCount = PageCountFor(playersCount);
        PageIndex = Math.Clamp(PageIndex, 0, pageCount - 1);
        var isPaged = pageCount > 1;
        var pageStart = PageIndex * PageSize;
        var pageRows = isPaged ? Math.Min(PageSize, playersCount - pageStart) : playersCount;
        var pagerHeight = isPaged ? PagerHeight() : 0f;

        using (var listChild = ImRaii.Child("###PlayerList", new Vector2(PlayerListLayout.PanelWidth, -pagerHeight), true, ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (listChild.Success)
                DrawPlayerRows(pageStart, pageRows);
        }

        if (isPaged)
            MeasurePager(() => DrawPager(pageCount));
    }

    private void DrawPlayerRows(int pageStart, int playersCount)
    {
        if (playersCount == 0)
        {
            ImGui.TextUnformatted("");
            return;
        }

        var shouldShowSeparator = Config.ShowCategorySeparator && string.IsNullOrEmpty(Config.SearchInput);

        using var clipper = new ListClipper(playersCount);
        while (clipper.Step())
        {
            ScrollToPendingPlayer(clipper.ItemsHeight);
            var players = Presenter.GetPlayers(pageStart + clipper.DisplayStart, pageStart + clipper.DisplayEnd);
            var anyPlayerDrawn = false;

            for (var i = 0; i < players.Count; i++)
            {
                using var group = ImRaii.Group();

                var player = players[i];
                // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                if (player != null)
                {
                    if (shouldShowSeparator && i > 0 && i < players.Count && player.PrimaryCategoryId != players[i - 1].PrimaryCategoryId)
                        DrawCategorySeparator();

                    DrawPlayer(player);
                    anyPlayerDrawn = true;
                }
            }

            if (!anyPlayerDrawn)
                ImGui.TextUnformatted("");
        }
    }


    private int PageSize => Math.Max(Config.PlayerListPageSize, 0);

    private int PageCountFor(int playersCount) =>
        PageSize == 0 ? 1 : Math.Max((playersCount + PageSize - 1) / PageSize, 1);

    private void TakePendingScrollTarget()
    {
        if (PendingScrollIndex != null || Presenter.ConsumeScrollTargetIndex() is not { } target)
            return;

        PageIndex = PageSize == 0 ? 0 : target / PageSize;
        PendingScrollIndex = PageSize == 0 ? target : target % PageSize;
    }

    private float PagerHeight() =>
        MeasuredPagerHeight > 0f ? MeasuredPagerHeight : ImGui.GetFrameHeightWithSpacing() * PagerHeightGuess;

    private void MeasurePager(Action drawPager)
    {
        var top = ImGui.GetCursorPosY();
        drawPager();
        MeasuredPagerHeight = ImGui.GetCursorPosY() - top;
    }

    private void GoToPage(int pageIndex)
    {
        PageIndex = pageIndex;
        PendingScrollIndex = 0;
    }

    private void DrawPager(int pageCount)
    {
        var isFirst = PageIndex == 0;
        var isLast = PageIndex == pageCount - 1;
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleLeft, FirstPageTooltip, isFirst))
            GoToPage(0);

        var barMin = ImGui.GetItemRectMin();

        var buttonWidth = ImGui.GetItemRectSize().X;
        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleLeft, PreviousPageTooltip, isFirst))
            GoToPage(PageIndex - 1);

        ImGui.SameLine();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var pickerWidth = ImGui.GetContentRegionAvail().X - (2 * (buttonWidth + spacing));
        DrawPagePicker(pickerWidth);

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleRight, NextPageTooltip, isLast))
            GoToPage(PageIndex + 1);

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleRight, LastPageTooltip, isLast))
            GoToPage(pageCount - 1);

        DrawPageList(pageCount, barMin, ImGui.GetItemRectMax());
    }

    private void DrawPagePicker(float width)
    {
        bool clicked;
        using (ImRaii.PushId(PageListId))
            clicked = GlassControls.Button(PageNumber(PageIndex), width / ImGuiHelpers.GlobalScale);

        if (!clicked)
            return;

        ImGui.OpenPopup(PageListId);
        IsPageListOpening = true;
    }

    private void DrawPageList(int pageCount, Vector2 barMin, Vector2 barMax)
    {
        var width = barMax.X - barMin.X;
        ImGui.SetNextWindowPos(new Vector2(barMin.X, barMax.Y), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        using var popup = Helper.BeginCardPopup(PageListId);
        if (!popup.Success)
            return;

        var rowHeight = MeasuredPageRowHeight > 0f ? MeasuredPageRowHeight : ImGui.GetFrameHeightWithSpacing();
        var listHeight = Math.Min(pageCount * rowHeight, MaxPageListHeight * ImGuiHelpers.GlobalScale);
        using var list = ImRaii.Child("###PlayerListPageRows", new Vector2(-1f, listHeight), false);
        if (!list.Success)
            return;

        for (var page = 0; page < pageCount; page++)
        {
            var rowTop = ImGui.GetCursorPosY();
            if (Gw.Row(PageNumber(page), default, default, null, null, false, default))
            {
                GoToPage(page);
                ImGui.CloseCurrentPopup();
            }

            MeasuredPageRowHeight = ImGui.GetCursorPosY() - rowTop;
            if (page == PageIndex && IsPageListOpening)
                ImGui.SetScrollHereY();
        }

        IsPageListOpening = false;
    }

    private static string PageNumber(int pageIndex) => (pageIndex + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);

    private static bool DrawPagerButton(FontAwesomeIcon icon, string tooltip, bool isDisabled)
    {
        using var disabled = ImRaii.Disabled(isDisabled);
        return GlassControls.IconButton(icon, ButtonStyle.Default, ButtonSize.Regular, tooltip) && !isDisabled;
    }

    private static void DrawCategorySeparator()
    {
        var start = ImGui.GetCursorScreenPos();
        var lineY = start.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
        var end = new Vector2(start.X + ImGui.GetContentRegionAvail().X, lineY);
        var color = ImGui.GetColorU32(ImGuiCol.Separator);
        ImGui.GetWindowDrawList().AddLine(new Vector2(start.X, lineY), end, color, 1f);
    }

    private void ScrollToPendingPlayer(float rowHeight)
    {
        if (PendingScrollIndex == null || rowHeight <= 0)
            return;

        ImGui.SetScrollY(PendingScrollIndex.Value * rowHeight);
        PendingScrollIndex = null;
    }

    private void OpenSettings() => Presenter.ShowPanel(PanelType.Settings);

    private void SelectMode(MainListMode mode)
    {
        var isSameMode = Config.MainListMode == mode;
        if (isSameMode && Config.PanelType != PanelType.Settings)
            return;

        Presenter.RememberOpenItem();
        if (!isSameMode)
            SwitchMode(mode);

        Presenter.RestoreOpenItem(mode);
    }

    private void SwitchMode(MainListMode mode)
    {
        Config.MainListMode = mode;
        ServiceContext.ConfigService.SaveConfig(Config);
        EncounterListComponent.Invalidate();
        SessionListComponent.Invalidate();
        CharactersLoadedAt = 0;
        Presenter.ClearCache();
    }

    private void OnPlayerFilterSelect(PlayerListFilter playerListFilter)
    {
        Config.PlayerListFilter = playerListFilter;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        PendingFilterUpdate = true;
    }

    private void DrawPlayerFilter(int playersCount)
    {
        if (Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            DrawListingFilter();
            return;
        }

        if (!FilterLabels.ContainsKey(Config.PlayerListFilter))
            OnPlayerFilterSelect(PlayerListFilter.AllPlayers);

        var filters = FilterOrder.Where(filter => filter == Config.PlayerListFilter || IsFilterAvailable(filter)).ToList();
        var labels = filters.Select(filter => FilterLabels[filter]).ToArray();
        var selected = Math.Max(filters.IndexOf(Config.PlayerListFilter), 0);
        if (Config.ShowPlayerCountInFilter)
            labels[selected] = $"{labels[selected]} ({playersCount.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)})";

        if (DrawFilterCombo(ref selected, labels))
            OnPlayerFilterSelect(filters[selected]);
    }

    private bool DrawFilterCombo(ref int selected, string[] labels)
    {
        if (!ShowsHideToggle || Config.ShowSearchBox)
            return Helper.PlainCombo("###PlayerList_Filter", ref selected, labels);

        ImGui.SetNextItemWidth(-HideToggleReserve);
        bool changed;
        using (ImRaii.PushId("###PlayerList_Filter"))
            changed = GlassControls.ComboBox(ref selected, labels);

        ImGui.SameLine();
        DrawHideToggle();
        return changed;
    }

    private static bool ShowsHideToggle => PlayerListHiding.IsConfigured;

    private float HideToggleReserve => MeasuredHideToggleWidth + ImGui.GetStyle().ItemSpacing.X;

    private void DrawHideToggle()
    {
        var isHiding = !PlayerListHiding.IsSuspended;
        var style = isHiding ? ButtonStyle.Prominent : ButtonStyle.Default;
        var tooltip = isHiding ? HidingTooltip : ShowingEveryoneTooltip;
        bool clicked;
        using (ImRaii.PushId("###PlayerList_HideToggle"))
            clicked = GlassControls.IconButton(FontAwesomeIcon.Filter, style, ButtonSize.Regular, tooltip);

        MeasuredHideToggleWidth = ImGui.GetItemRectSize().X;
        if (!clicked)
            return;

        PlayerListHiding.IsSuspended = isHiding;
        PendingFilterUpdate = true;
    }

    private static bool IsFilterAvailable(PlayerListFilter filter) => filter switch
    {
        PlayerListFilter.RecentPlayers => ServiceContext.ConfigService.GetConfig().PlayerSortOrder != PlayerSortOrder.Recent,
        PlayerListFilter.MostSeenPlayers => ServiceContext.ConfigService.GetConfig().PlayerSortOrder != PlayerSortOrder.MostSeen,
        PlayerListFilter.CurrentParty => PartyRoster.ReadCurrentContentIds().Count > 1,
        PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.HasGroupedPlayers(),
        PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.HasTaggedPlayers(),
        PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentCategories().Count > 0,
        PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListTypes().Count > 0,
        _ => true,
    };

    private void DrawListingFilter()
    {
        if (GlassControls.Button(ListingFilterLabel, ImGui.GetContentRegionAvail().X / ImGuiHelpers.GlobalScale))
            Presenter.RestoreListFilter();

        Gw.TooltipFor(ImGui.IsItemHovered(), ListingFilterHelp);
    }

    private void DrawContentFilters()
    {
        var categories = ServiceContext.PlayerCacheService.GetContentCategories();
        if (categories.Count == 0)
            return;

        var categoryIndex = Math.Max(categories.IndexOf(Config.FilterDutyCategory), 0);
        Helper.PlainCombo("###PlayerList_ContentTypeFilter", ref categoryIndex, categories.Select(DutyCategories.Name));
        var category = categories[categoryIndex];
        if (category != Config.FilterDutyCategory)
        {
            Config.FilterDutyCategory = category;
            Config.FilterDutyTerritoryId = AllDutiesId;
            SaveListFilter();
        }

        if (DutyCategories.HasSpecificDuties(category))
            DrawDutyFilter(category);
    }

    private void DrawDutyFilter(DutyCategory category)
    {
        var duties = ServiceContext.PlayerCacheService.GetContentDuties(category);
        var dutyIds = duties.Prepend(AllDutiesId).ToList();
        var labels = duties.Select(PlayerViewMapper.DutyName).Prepend(AllDutiesLabel);
        var dutyIndex = Math.Max(dutyIds.IndexOf(Config.FilterDutyTerritoryId), 0);
        Helper.PlainCombo("###PlayerList_DutyFilter", ref dutyIndex, labels);
        if (dutyIds[dutyIndex] == Config.FilterDutyTerritoryId)
            return;

        Config.FilterDutyTerritoryId = dutyIds[dutyIndex];
        SaveListFilter();
    }

    private void DrawSocialListFilter()
    {
        var listTypes = ServiceContext.PlayerCacheService.GetSocialListTypes().Prepend(SocialListType.None).ToList();
        var labels = listTypes.Select(listType => listType == SocialListType.None ? AllSocialListsLabel : listType.ToLocalizedString());
        var listIndex = Math.Max(listTypes.IndexOf(Config.FilterSocialListType), 0);
        Helper.PlainCombo("###PlayerList_SocialListFilter", ref listIndex, labels);
        if (listTypes[listIndex] == Config.FilterSocialListType)
            return;

        Config.FilterSocialListType = listTypes[listIndex];
        SaveListFilter();
    }

    private void SaveListFilter()
    {
        PageIndex = 0;
        ServiceContext.ConfigService.SaveConfig(Config);
        Presenter.ClearCache();
    }

    private void DrawControls(int playersCount)
    {
        using (ImRaii.Group())
        {
            if (Config.ShowPlayerFilter)
                DrawPlayerFilter(playersCount);

            // Category Filter
            if (Config.PlayerListFilter == PlayerListFilter.PlayersByCategory)
            {
                var categoryFilters = ServiceContext.CategoryService.GetCategoryFilters();
                if (!categoryFilters.FilterIds.Contains(Config.FilterCategoryId))
                    Config.FilterCategoryId = 0;

                using var disabled = ImRaii.Disabled(categoryFilters.TotalFilters == 0);

                var filterCategoryIndex = Math.Max(categoryFilters.FilterIds.IndexOf(Config.FilterCategoryId), 0);
                if (Helper.PlainCombo("###PlayerList_CategoryFilter", ref filterCategoryIndex, categoryFilters.FilterNames))
                {
                    Config.FilterCategoryIndex = filterCategoryIndex;
                    Config.FilterCategoryId = categoryFilters.FilterIds[Config.FilterCategoryIndex];
                    ServiceContext.ConfigService.SaveConfig(Config);
                    Presenter.ClearCache();
                }
            }

            // Tag Filter
            if (Config.PlayerListFilter == PlayerListFilter.PlayersByTag)
            {
                var tagFilters = ServiceContext.TagService.GetTagFilters();
                if (!tagFilters.FilterIds.Contains(Config.FilterTagId))
                    Config.FilterTagId = 0;

                using var disabled = ImRaii.Disabled(tagFilters.TotalFilters == 0);

                var filterTagIndex = Math.Max(tagFilters.FilterIds.IndexOf(Config.FilterTagId), 0);
                if (Helper.PlainCombo("###PlayerList_TagFilter", ref filterTagIndex, tagFilters.FilterNames))
                {
                    Config.FilterTagIndex = filterTagIndex;
                    Config.FilterTagId = tagFilters.FilterIds[Config.FilterTagIndex];
                    ServiceContext.ConfigService.SaveConfig(Config);
                    Presenter.ClearCache();
                }
            }

            if (Config.PlayerListFilter == PlayerListFilter.PlayersByContentType)
                DrawContentFilters();

            if (Config.PlayerListFilter == PlayerListFilter.PlayersBySocialList)
                DrawSocialListFilter();

            // Search Box
            if (Config.ShowSearchBox)
            {
                var searchInput = Config.SearchInput;

                ImGui.SetNextItemWidth(ShowsHideToggle ? -HideToggleReserve : -1);
                var searchChanged = Helper.GlassSearch("###PlayerList_Search", Language.SearchPlayersHint, ref searchInput, 1000);
                if (ShowsHideToggle)
                {
                    ImGui.SameLine();
                    DrawHideToggle();
                }

                if (searchChanged)
                {
                    // Reset logic for empty input
                    if (string.IsNullOrWhiteSpace(searchInput))
                    {
                        Config.SearchInput = string.Empty;
                        IsSearchDirty = true;
                        PendingFilterUpdate = true;
                        Presenter.ClearCache();
                    }
                    else if (IsValidInput(searchInput))
                    {
                        Config.SearchInput = searchInput;
                        LastInputTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                        if (PlayerSearchService.IsValidSearch(Config.SearchInput))
                        {
                            IsSearchDirty = true;
                        }
                        else
                        {
                            IsSearchDirty = false;
                            PendingFilterUpdate = false;
                        }
                    }
                }

                if (IsSearchDirty && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - LastInputTime > DebounceTime)
                {
                    IsSearchDirty = false;
                    PendingFilterUpdate = true;
                }
            }

            // Dummy spacing if nothing available so can still open menu
            if (Config is { ShowSearchBox: false, ShowPlayerFilter: false })
                ImGuiHelpers.ScaledDummy(new Vector2(Config.MainWindowWidth, 5f));
        }

        // Open config popup on right click
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup("###HaveWeMet_Menu_Popup");

        // Config menu popup
        using var popup = ImRaii.Popup("###HaveWeMet_Menu_Popup", ImGuiWindowFlags.Popup);
        if (!popup.Success)
            return;

        if (ImGui.MenuItem(Language.AddPlayer))
            Presenter.TogglePanel(PanelType.AddPlayer);

        if (ImGui.MenuItem(Language.OpenSettings))
            OpenSettings();
    }


    private static bool IsValidInput(string input)
    {
        var colonIndex = input.IndexOf(':');
        if (colonIndex == input.Length - 1)
            return false;

        if (colonIndex == -1)
            return !input.Contains('!') && !input.Contains('*');

        for (var i = 0; i < colonIndex; i++)
            if (input[i] == '!' || input[i] == '*')
                return false;

        return true;
    }

    private void DrawYourCharacters()
    {
        foreach (var character in YourCharactersByEncounters())
        {
            var isSelected = Presenter.GetSelectedPlayer()?.Id == character.Id;
            DrawCharacterRow(character, isSelected);

            var menuId = $"###CharacterMenu_{character.Id}";
            GlassMenu.OpenOnRightClick(menuId);
            DrawCharacterMenu(menuId, character, isSelected);
        }
    }

    private void DrawCharacterRow(Player character, bool isSelected)
    {
        using var group = ImRaii.Group();
        using var font = Plugin.Fonts.PlayerList.Push();
        if (ImGui.Selectable($"###CharacterSelectable{character.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
            ToggleOpenPlayer(character, isSelected);

        PlayerNameText.Draw(character, displayName: CharacterNames.GetValueOrDefault(character.Id));
    }

    private void DrawCharacterMenu(string menuId, Player character, bool isSelected)
    {
        using var popup = GlassMenu.Begin(menuId);
        if (!popup.Success)
            return;

        DrawOpenOrClose(character, isSelected);
        if (GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
            DeletePrompt.AskToDelete(string.Format(DeleteCharacterQuestion, character.Name), () => AskToReallyDeleteCharacter(character), CharacterDeleteDelaySeconds);
    }

    private void AskToReallyDeleteCharacter(Player character) =>
        DeletePrompt.AskToDelete(string.Format(ReallyDeleteCharacterQuestion, character.Name), () => DeleteCharacter(character), CharacterDeleteDelaySeconds);

    private void DeleteCharacter(Player character)
    {
        CloseIfOpen(character);
        LocalPlayerService.DeleteYourCharacter(character);
        CharactersLoadedAt = 0;
    }

    private List<Player> YourCharactersByEncounters()
    {
        var isFresh = CharactersLoadedAt != 0 && Environment.TickCount64 - CharactersLoadedAt < CharacterReloadIntervalMs;
        if (isFresh)
            return SortedCharacters;

        var encounterCounts = EncounterService.GetDutyCountsByCharacter();
        SortedCharacters = ServiceContext.PlayerCacheService.GetYourCharacters()
            .OrderByDescending(character => encounterCounts.GetValueOrDefault(character.ContentId))
            .ToList();
        CharacterNames = SortedCharacters.ToDictionary(character => character.Id, CharacterName);
        CharactersLoadedAt = Environment.TickCount64;
        return SortedCharacters;
    }

    private static string CharacterName(Player character)
    {
        var displayName = LocalPlayerService.CharacterDisplayName(character.ContentId);
        return displayName.Length > 0 ? displayName : character.Name;
    }

    private void ToggleOpenPlayer(Player player, bool isSelected)
    {
        if (isSelected && Config.PanelType == PanelType.Player)
        {
            Presenter.ClosePlayer();
            Presenter.HidePanel();
            return;
        }

        Presenter.SelectPlayer(player);
        Presenter.ShowPanel(PanelType.Player);
    }

    private void DrawPlayer(Player player)
    {
        bool isSelected;
        using (ImRaii.Group())
        {
            using var font = Plugin.Fonts.PlayerList.Push();
            isSelected = Presenter.GetSelectedPlayer()?.Id == player.Id;
            if (ImGui.Selectable($"###PlayerSelectable{player.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
                ToggleOpenPlayer(player, isSelected);

            PlayerNameText.Draw(player);
        }

        var menuId = $"###PlayerList_Popup_{player.Id}";
        GlassMenu.OpenOnRightClick(menuId);
        DrawPlayerMenu(menuId, player, isSelected);
    }

    private void DrawPlayerMenu(string menuId, Player player, bool isSelected)
    {
        using var popup = GlassMenu.Begin(menuId);
        if (!popup.Success)
            return;

        DrawOpenOrClose(player, isSelected);
        if (player.IsCurrent)
            DrawTargetItems(player);

        PlayerAssignMenus.Draw(player);
        if (!player.IsYourCharacter && GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
            DeletePrompt.AskToDeleteOrBatch(string.Format(DeletePlayerQuestion, player.Name), ConfirmPrompt.PlayersName, () => DeletePlayer(player), () => Presenter.OpenBatchDelete(DataActionType.DeletePlayers));
    }

    private void CloseIfOpen(Player player)
    {
        if (Presenter.GetSelectedPlayer()?.Id != player.Id)
            return;

        Presenter.ClosePlayer();
        Presenter.HidePanel();
    }

    private void DeletePlayer(Player player)
    {
        CloseIfOpen(player);
        ServiceContext.PlayerDataService.DeletePlayer(player.Id);
    }

    private void DrawOpenOrClose(Player player, bool isSelected)
    {
        if (isSelected)
        {
            if (!GlassMenu.Item(Language.ClosePlayer, FontAwesomeIcon.Times))
                return;

            Presenter.ClosePlayer();
            Presenter.HidePanel();
            return;
        }

        if (!GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
            return;

        Presenter.SelectPlayer(player);
        Presenter.ShowPanel(PanelType.Player);
    }

    private static void DrawTargetItems(Player player)
    {
        if (GlassMenu.Item(Language.TargetPlayer, FontAwesomeIcon.Crosshairs))
            Plugin.TargetManager.SetTarget(player.EntityId);

        if (GlassMenu.Item(Language.FocusTargetPlayer, FontAwesomeIcon.Bullseye))
            Plugin.TargetManager.SetFocusTarget(player.EntityId);

        if (GlassMenu.Item(Language.ExaminePlayer, FontAwesomeIcon.Search))
            Plugin.TargetManager.ExamineTarget(player.EntityId);

        if (GlassMenu.Item(Language.OpenPlayerPlate, FontAwesomeIcon.IdCard))
            Plugin.TargetManager.OpenPlateWindow(player.EntityId);
    }
}
