using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerListComponent : ViewComponent
{
    private const int DebounceTime = 1000;
    private readonly IMainPresenter Presenter;
    private const ImGuiWindowFlags StaticPanelFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    private const long CharacterReloadIntervalMs = 30000;
    private List<Player> SortedCharacters = [];
    private long CharactersLoadedAt;

    private readonly EncounterListComponent EncounterListComponent;
    private readonly GroupListComponent GroupListComponent = new();
    private readonly SideRailComponent SideRail;
    private int? PendingScrollIndex;
    private List<Category> Categories = null!;
    private List<string> CategoryNames = null!;
    private bool PendingFilterUpdate;
    private long LastInputTime;
    private bool IsSearchDirty;

    public PlayerListComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
        EncounterListComponent = new EncounterListComponent(presenter);
        SideRail = new SideRailComponent(SelectMode, ToggleSettings);
    }

    public override void Draw()
    {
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

        if (Config.MainListMode == MainListMode.Groups)
        {
            using var groupPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, ImGuiWindowFlags.HorizontalScrollbar);
            if (groupPanel.Success)
                GroupListComponent.Draw();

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

        if (Config.MainListMode == MainListMode.Encounters)
        {
            using var encounterPanel = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
            if (!encounterPanel.Success)
                return;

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
        }

        Categories = ServiceContext.CategoryService.GetCategories(false);
        CategoryNames = ServiceContext.CategoryService.GetCategoryNames(false, false);
        var playersCount = Presenter.GetPlayersCount();

        using var panelChild = ImRaii.Child("###LeftPanel", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPanelFlags);
        if (!panelChild.Success)
            return;

        DrawControls(playersCount);

        using var listChild = ImRaii.Child("###PlayerList", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (!listChild.Success)
            return;

        if (playersCount == 0)
        {
            ImGui.TextUnformatted("");
            return;
        }

        PendingScrollIndex ??= Presenter.ConsumeScrollTargetIndex();
        var shouldShowSeparator = Config.ShowCategorySeparator && string.IsNullOrEmpty(Config.SearchInput);

        using var clipper = new ListClipper(playersCount);
        while (clipper.Step())
        {
            ScrollToPendingPlayer(clipper.ItemsHeight);
            var players = Presenter.GetPlayers(clipper.DisplayStart, clipper.DisplayEnd);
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

    private void ToggleSettings() => Presenter.TogglePanel(PanelType.Settings);

    private void SelectMode(MainListMode mode)
    {
        if (Config.PanelType == PanelType.Settings)
            Presenter.HidePanel();

        if (Config.MainListMode == mode)
            return;

        Config.MainListMode = mode;
        ServiceContext.ConfigService.SaveConfig(Config);
        EncounterListComponent.Invalidate();
        CharactersLoadedAt = 0;
        Presenter.ClearCache();
    }

    private void OnPlayerFilterSelect(PlayerListFilter playerListFilter)
    {
        Config.PlayerListFilter = playerListFilter;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        PendingFilterUpdate = true;
    }

    private void DrawControls(int playersCount)
    {
        using (ImRaii.Group())
        {
            // Player Filter
            if (Config.ShowPlayerFilter)
            {
                var playerListFilter = Config.PlayerListFilter;
                if (Config.ShowPlayerCountInFilter)
                {
                    var playerCountString = $"({playersCount.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)})";
                    if (Helper.Combo("###PlayerList_Filter", ref playerListFilter, playerCountString))
                        OnPlayerFilterSelect(playerListFilter);
                }
                else
                {
                    if (Helper.Combo("###PlayerList_Filter", ref playerListFilter, -1, false))
                        OnPlayerFilterSelect(playerListFilter);
                }
            }

            // Category Filter
            if (Config.PlayerListFilter == PlayerListFilter.PlayersByCategory)
            {
                var categoryFilters = ServiceContext.CategoryService.GetCategoryFilters();
                using var disabled = ImRaii.Disabled(categoryFilters.TotalFilters == 0);

                var filterCategoryIndex = Config.FilterCategoryIndex;
                if (Helper.Combo("###PlayerList_CategoryFilter", ref filterCategoryIndex, categoryFilters.FilterNames, -1, false))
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
                using var disabled = ImRaii.Disabled(tagFilters.TotalFilters == 0);

                var filterTagIndex = Config.FilterTagIndex;
                if (Helper.Combo("###PlayerList_TagFilter", ref filterTagIndex, tagFilters.FilterNames, -1, false))
                {
                    Config.FilterTagIndex = filterTagIndex;
                    Config.FilterTagId = tagFilters.FilterIds[Config.FilterTagIndex];
                    ServiceContext.ConfigService.SaveConfig(Config);
                    Presenter.ClearCache();
                }
            }

            // Search Box
            if (Config.ShowSearchBox)
            {
                var searchInput = Config.SearchInput;

                ImGui.SetNextItemWidth(-1);
                if (Helper.GlassSearch("###PlayerList_Search", Language.SearchPlayersHint, ref searchInput, 1000))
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
            ToggleSettings();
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
            using var group = ImRaii.Group();
            using var font = Plugin.Fonts.PlayerList.Push();
            var isSelected = Presenter.GetSelectedPlayer()?.Id == character.Id;
            if (ImGui.Selectable($"###CharacterSelectable{character.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), 0)))
                ToggleOpenPlayer(character, isSelected);

            PlayerNameText.Draw(character);
        }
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
        CharactersLoadedAt = Environment.TickCount64;
        return SortedCharacters;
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

        // open menu options for selected player
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup($"###PlayerList_Popup_{player.Id}");

        // pop up for selected player
        using var popup = ImRaii.Popup($"###PlayerList_Popup_{player.Id}");
        if (!popup.Success)
            return;

        if (isSelected)
        {
            if (ImGui.MenuItem(Language.ClosePlayer))
            {
                Presenter.ClosePlayer();
                Presenter.HidePanel();
            }
        }
        else
        {
            if (ImGui.MenuItem(Language.OpenPlayer))
            {
                Presenter.SelectPlayer(player);
                Presenter.ShowPanel(PanelType.Player);
            }
        }

        if (player.IsCurrent)
        {
            if (ImGui.MenuItem(Language.TargetPlayer))
                Plugin.TargetManager.SetTarget(player.EntityId);

            if (ImGui.MenuItem(Language.FocusTargetPlayer))
                Plugin.TargetManager.SetFocusTarget(player.EntityId);

            if (ImGui.MenuItem(Language.ExaminePlayer))
                Plugin.TargetManager.ExamineTarget(player.EntityId);

            if (ImGui.MenuItem(Language.OpenPlayerPlate))
                Plugin.TargetManager.OpenPlateWindow(player.EntityId);
        }

        // sub menu for selecting category
        if (CategoryNames.Count > 0)
        {
            using var menu = ImRaii.Menu(Language.AssignPlayerCategory);
            if (!menu.Success)
                return;

            var playerAddedGroupIds = player.GroupLinks
                .Where(link => link.Source == GroupSource.Manual)
                .Select(link => link.CategoryId)
                .ToHashSet();
            for (var j = 0; j < CategoryNames.Count; j++)
            {
                var isPlayerAdded = playerAddedGroupIds.Contains(Categories[j].Id);
                if (ImGui.MenuItem(CategoryNames[j], string.Empty, isPlayerAdded, true))
                {
                    if (isPlayerAdded)
                        PlayerCategoryService.RemoveSourceFromPlayer(player.Id, Categories[j].Id, GroupSource.Manual);
                    else
                        PlayerCategoryService.AssignCategoryToPlayer(player.Id, Categories[j].Id, GroupSource.Manual);
                }
            }
        }
    }
}
