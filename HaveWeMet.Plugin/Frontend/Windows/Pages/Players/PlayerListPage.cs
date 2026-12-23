using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class PlayerListPage : PlayerListPageBase
{
    #region Fields

    private const int DebounceTime = 1000;
    private const int MaxSearchLength = 1000;
    private const uint AllDutiesId = 0;

    #endregion

    #region Properties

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

    private PlayerListLoader PlayerListLoader { get; }
    private ScrollingList<Player> PlayerRows { get; }
    private float MeasuredHideToggleWidth { get; set; } = 30f;
    private bool PendingFilterUpdate { get; set; }
    private long LastInputTime { get; set; }
    private bool IsSearchDirty { get; set; }

    public override MainListMode Mode => MainListMode.Players;

    private bool IsListingAllGroups => this.Config.PlayerListFilter == PlayerListFilter.PlayersByGroup && this.Config.FilterCategoryId == PlayerCacheService.AllFilterId;

    private bool IsAlphabetical => !this.IsListingAllGroups &&
                                   this.Config.PlayerSortOrder == PlayerSortOrder.Alphabetical &&
                                   this.Config.PlayerListFilter != PlayerListFilter.RecentPlayers &&
                                   this.Config.PlayerListFilter != PlayerListFilter.MostSeenPlayers;

    private static bool ShowsHideToggle => SeenMinimum.IsConfigured && SeenMinimum.AppliesToList;

    private float HideToggleReserve => this.MeasuredHideToggleWidth + ImGui.GetStyle().ItemSpacing.X;

    #endregion

    #region Constructors

    public PlayerListPage(IMainPresenter presenter) : base(presenter, "##PlayerListDeletePrompt")
    {
        this.PlayerListLoader = presenter.PlayerListLoader;
        this.PlayerRows = new ScrollingList<Player>("###PlayerList", new ScrollingListRow<Player>(p => $"{p.Id}", this.IsOpen, RowHeight, DrawPlayer, this.ToggleOpen, this.DrawPlayerMenu, this.DrawGroupSeparator));
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        if (!PlayerSearchService.IsValidSearch(this.Config.SearchInput))
        {
            this.PlayerListLoader.ClearCache();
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

        var playersCount = this.PlayerListLoader.GetPlayersCount();
        this.DrawControls(playersCount);
        var scrollTarget = this.PlayerRows.Pager.HasPendingScroll ? null : this.PlayerListLoader.ConsumeScrollTargetIndex();
        if (scrollTarget != null)
        {
            this.PlayerRows.Pager.GoToItem(scrollTarget.Value, this.Config.PlayerListPageSize);
        }

        this.PlayerRows.Draw(playersCount, this.PlayerListLoader.GetPlayers, this.Config.PlayerListPageSize, describe_rows: this.IsAlphabetical ? this.LettersOnPage : null);
    }

    private void DrawControls(int players_count)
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

    private void DrawGroupSeparator(Player player_above, Player player_below)
    {
        if (this.Config.ShowCategorySeparator && this.IsListingAllGroups && player_above.PrimaryGroupId != player_below.PrimaryGroupId)
        {
            var start = ImGui.GetCursorScreenPos();
            var lineY = start.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
            ImGui.GetWindowDrawList().AddLine(new Vector2(start.X, lineY), new Vector2(start.X + ImGui.GetContentRegionAvail().X, lineY), ImGui.GetColorU32(ImGuiCol.Separator), 1f);
        }
    }

    private static void DrawPlayer(Player listed_player)
    {
        using var group = ImRaii.Group();
        using var font = Plugin.Fonts.PlayerList.Push();
        PlayerNameText.Draw(listed_player);
    }

    private void DrawPlayerMenu(Player clicked_player)
    {
        this.DrawOpenOrClose(clicked_player);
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

    #endregion

    #region Actions

    public override void Invalidate() => this.PlayerListLoader.ClearCache();

    private void OnPlayerFilterSelect(PlayerListFilter player_list_filter)
    {
        this.Config.PlayerListFilter = player_list_filter;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        this.PendingFilterUpdate = true;
    }

    private void SaveListFilter()
    {
        this.PlayerRows.Pager.GoToFirstPage();
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.PlayerListLoader.ClearCacheNow();
    }

    private void Search(string typed_text)
    {
        if (string.IsNullOrWhiteSpace(typed_text))
        {
            this.Config.SearchInput = string.Empty;
            this.PendingFilterUpdate = true;
            this.PlayerListLoader.ClearCache();
        }
        else if (IsValidInput(typed_text))
        {
            this.Config.SearchInput = typed_text;
            this.LastInputTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this.IsSearchDirty = PlayerSearchService.IsValidSearch(typed_text);
            this.PendingFilterUpdate = this.PendingFilterUpdate && this.IsSearchDirty;
        }
    }

    private void DeletePlayer(Player player_to_delete)
    {
        this.CloseIfOpen(player_to_delete);
        ServiceContext.PlayerDataService.DeletePlayer(player_to_delete.Id);
    }

    #endregion

    #region Loading

    private string? LettersOnPage(int page_start, int page_end)
    {
        return LetterRange.Of(this.PlayerListLoader.GetPlayers(page_start, page_end)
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

    #endregion
}
