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
    private const string DeletePlayerQuestion = "Delete player {0}?";
    private const int CharacterDeleteDelaySeconds = 5;
    private const string DeleteCharacterQuestion = "Delete {0}? This deletes the character and every encounter played on them, for everyone who was in them.";
    private const string ReallyDeleteCharacterQuestion = "Are you sure? Most of what Have We Met? knows comes through your characters, so deleting {0} loses everything you saw and recorded on them. This can't be undone.";
    private readonly ConfirmPrompt DeletePrompt = new("##PlayerListDeletePrompt");
    private const ImGuiWindowFlags StaticPanelFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    private const long CharacterReloadIntervalMs = 30000;
    private List<Player> SortedCharacters = [];
    private Dictionary<int, string> CharacterNames = [];
    private long CharactersLoadedAt;

    private readonly EncounterListComponent EncounterListComponent;
    private readonly SessionListComponent SessionListComponent;
    private readonly GroupListComponent GroupListComponent = new();
    private readonly SideRailComponent SideRail;
    private int? PendingScrollIndex;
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
        }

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
