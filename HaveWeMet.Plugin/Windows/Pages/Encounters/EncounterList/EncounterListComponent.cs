using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class EncounterListComponent : ComponentBase
{
    #region Fields

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;
    private string SearchText = string.Empty;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private ConfirmPrompt DeletePrompt { get; } = new("##EncounterListDeletePrompt");
    private List<EncounterListItem> AllItems { get; set; } = [];
    private List<EncounterListItem> VisibleItems { get; set; } = [];
    private List<DutyCategory> FilterCategories { get; set; } = [];
    private static EncounterFilter[] FilterOrder { get; } = [EncounterFilter.AllEncounters, EncounterFilter.ByDutyType, EncounterFilter.ClearedEncounters, EncounterFilter.SoloEncounters];
    private long LoadedAt { get; set; }
    private ListQuery? AppliedQuery { get; set; }
    private int LastShownEncounterId { get; set; }
    private ListQuery? PagedQuery { get; set; }
    private ListPager Pager { get; } = new("###EncounterList");

    private bool IsRaidOpen => this.Presenter.SelectedEventId != 0 && this.AllItems.Any(i => i.IsRaid && i.Event!.Id == this.Presenter.SelectedEventId);

    private bool ShowsTimeLine => this.Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => this.ShowsTimeLine ? ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    private float ItemHeight => this.DateLineHeight + DefaultTagLabel.RowHeight;

    #endregion

    #region Constructors

    public EncounterListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        if (this.LoadedAt == 0 || Environment.TickCount64 - this.LoadedAt >= ReloadIntervalMs)
        {
            this.Reload();
        }

        this.RefreshVisibleItems();
        this.ShowSelectedEncounter();

        if (this.Config.ShowEncounterFilter)
        {
            this.DrawFilterCombo();
        }

        if (this.ActiveFilter() == EncounterFilter.ByDutyType && this.FilterCategories.Count != 0)
        {
            this.DrawDutyTypeCombo();
        }

        if (this.Config.ShowEncounterSearchBox)
        {
            ImGui.SetNextItemWidth(-1);
            GlassControls.SearchField("###EncounterList_Search", Language.SearchEncounters, ref this.SearchText, MaxSearchLength);
        }

        this.RefreshVisibleItems();
        this.Pager.DrawList(this.VisibleItems.Count, this.Config.EncounterListPageSize, this.DrawRows, this.Config.EncounterSortOrder == EncounterSortOrder.Alphabetical ? this.LettersOnPage : null);
    }

    private void DrawFilterCombo()
    {
        var labels = FilterOrder.Select(f => LanguageLookup.TextOf(f.ToString()))
                                .ToArray();
        var selected = Math.Max(Array.IndexOf(FilterOrder, this.Config.EncounterFilter), 0);
        if (this.Config.ShowEncounterCountInFilter)
        {
            labels[selected] = $"{labels[selected]} ({this.VisibleItems.Count.ToString("N0", CultureInfo.CurrentCulture)})";
        }

        if (Dropdown.Draw("###EncounterList_Filter", ref selected, labels))
        {
            this.Config.EncounterFilter = FilterOrder[selected];
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void DrawDutyTypeCombo()
    {
        var dutyTypes = this.FilterCategories.Select(c => new DropdownOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                             .ToList();
        var selectedId = (int)this.SelectedCategory();
        if (Dropdown.DrawWithIcons("###EncounterList_DutyType", dutyTypes, ref selectedId))
        {
            this.Config.EncounterDutyCategoryFilter = (DutyCategory)selectedId;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void DrawRows(int page_start, int row_count)
    {
        if (this.VisibleItems.Count == 0)
        {
            ImGui.TextUnformatted(Language.NoEncounters);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.Pager.ApplyPendingScroll(clipper.ItemsHeight);
            var lastIndex = Math.Min(page_start + clipper.DisplayEnd, this.VisibleItems.Count);
            for (var index = page_start + clipper.DisplayStart; index < lastIndex; index++)
            {
                this.DrawItem(this.VisibleItems[index]);
                this.DrawItemMenu(this.VisibleItems[index]);
            }
        }
    }

    private void DrawItem(EncounterListItem listed_encounter)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(listed_encounter.TerritoryId), IsShownCleared(listed_encounter));

        var isSelected = this.IsSelected(listed_encounter);
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###EncounterListRow_{listed_encounter.RowKey}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), this.ItemHeight)))
        {
            this.ToggleOpen(listed_encounter);
        }

        GlassMenu.OpenOnRightClick(MenuId(listed_encounter));

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (this.ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), this.TimeLine(listed_encounter.Created));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, this.DateLineHeight));
        RatingMark.DrawBefore(RatingOf(listed_encounter));

        DrawPill(listed_encounter);
        if (IsShownCleared(listed_encounter))
        {
            ClearedMark.DrawInPillRow(listed_encounter.TerritoryId);
        }

        ImGui.SetCursorScreenPos(nextRowStart);
    }

    private static void DrawPill(EncounterListItem listed_encounter)
    {
        var eventTagType = listed_encounter.Event == null ? null : FieldOpEvents.TagTypeOf(listed_encounter.Event.Type);
        if (listed_encounter.GroupedRuns != null)
        {
            RunGroupLabel.TitlePill(listed_encounter.GroupedRuns, listed_encounter.DutyName);
        }
        else if (listed_encounter.IsHuntTrain)
        {
            HuntTrainLabel.Pill(listed_encounter.DutyName);
        }
        else if (listed_encounter.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (eventTagType != null)
        {
            DefaultTagLabel.Default(eventTagType.Value, listed_encounter.Event!.GameId, listed_encounter.DutyName);
        }
        else if (listed_encounter.IsRanked)
        {
            DefaultTagLabel.Map(listed_encounter.TerritoryId, listed_encounter.DutyName, listed_encounter.IsRanked);
        }
        else
        {
            DefaultTagLabel.Duty(listed_encounter.TerritoryId, listed_encounter.DutyName);
        }
    }

    private void DrawItemMenu(EncounterListItem clicked_item)
    {
        using var popup = GlassMenu.Begin(MenuId(clicked_item));
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(Language.OpenEncounter, FontAwesomeIcon.FolderOpen))
        {
            this.Open(clicked_item);
        }

        if (clicked_item.GroupedRuns != null)
        {
            return;
        }

        using var disabled = ImRaii.Disabled(ServiceContext.EncounterService.CurrentEncounter?.Id == clicked_item.Id);
        if (!clicked_item.IsFloorSet && ShowsClears(clicked_item))
        {
            this.DrawClearedToggle(clicked_item);
        }

        if (clicked_item.IsFloorSet)
        {
            if (GlassMenu.Item(Language.DeleteFloorSet, FontAwesomeIcon.Trash))
            {
                this.DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(DeepDungeonRun.IsOnlyFloorSet(clicked_item.Id)), () => this.DeleteFloorSet(clicked_item));
            }
        }
        else if (!clicked_item.IsRaid && GlassMenu.Item(Language.DeleteEncounter, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDeleteOrBatch(Language.DeleteForEveryoneQuestion, Language.BatchDeleteEncountersNote, () => this.DeleteEncounter(clicked_item), () => this.Presenter.OpenBatchDelete(DeletionType.DeleteEncounters));
        }
    }

    private void DrawClearedToggle(EncounterListItem clicked_item)
    {
        if (GlassMenu.Item(clicked_item.IsCleared ? Language.MarkAsNotCleared : Language.MarkAsCleared, clicked_item.IsCleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
        {
            SetCleared(clicked_item, !clicked_item.IsCleared);
            this.Invalidate();
            if (this.IsSelected(clicked_item))
            {
                this.Open(clicked_item);
            }
        }
    }

    private static string MenuId(EncounterListItem listed_encounter)
    {
        return $"###EncounterListMenu_{listed_encounter.RowKey}";
    }

    private string TimeLine(long created)
    {
        return this.Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeAgo() : EncounterFormat.LocalTime(created);
    }

    #endregion

    #region Actions

    public void Invalidate() => this.LoadedAt = 0;

    private void ShowSelectedEncounter()
    {
        var selectedId = this.Presenter.SelectedEncounterId;
        if (selectedId == this.LastShownEncounterId)
        {
            return;
        }

        this.LastShownEncounterId = selectedId;
        if (selectedId == 0)
        {
            return;
        }

        this.Reload();
        this.RefreshVisibleItems();
        this.ListEncounter(selectedId);

        var selectedIndex = this.VisibleItems.FindIndex(this.IsSelected);
        if (selectedIndex >= 0 && !this.Pager.IsOnPage(selectedIndex, this.Config.EncounterListPageSize))
        {
            this.Pager.GoToItem(selectedIndex, this.Config.EncounterListPageSize);
        }
    }

    private void ListEncounter(int selected_id)
    {
        if (this.IsVisible(selected_id) || !this.AllItems.Any(i => Holds(i, selected_id)))
        {
            return;
        }

        this.SearchText = string.Empty;
        this.RefreshVisibleItems();
        if (!this.IsVisible(selected_id))
        {
            var isSolo = this.AllItems.Any(i => Holds(i, selected_id) && !i.HasPlayers);
            this.Config.EncounterFilter = isSolo ? EncounterFilter.SoloEncounters : EncounterFilter.AllEncounters;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            this.RefreshVisibleItems();
        }
    }

    private void ToggleOpen(EncounterListItem clicked_item)
    {
        var isOpen = this.IsSelected(clicked_item) && (clicked_item.GroupedRuns == null || this.Presenter.IsRunGroupOpen);
        if (isOpen && this.Config.PanelType == PanelType.Encounter)
        {
            this.Presenter.CloseEncounter();
        }
        else
        {
            this.Open(clicked_item);
        }
    }

    private void Open(EncounterListItem item_to_open)
    {
        if (item_to_open.IsRaid)
        {
            this.Presenter.OpenEvent(item_to_open.Event!);
        }
        else if (item_to_open.GroupedRuns != null)
        {
            this.Presenter.OpenRunGroup(item_to_open.GroupedRuns);
        }
        else
        {
            this.Presenter.OpenEncounter(item_to_open.Id);
        }
    }

    private static void SetCleared(EncounterListItem changed_item, bool is_cleared)
    {
        if (changed_item.IsRaid)
        {
            FieldOpEvents.SetCleared(changed_item.Event!.Id, is_cleared);
        }
        else
        {
            PlayerEncounterService.SetEncounterCleared(changed_item.Id, is_cleared);
        }
    }

    private void DeleteFloorSet(EncounterListItem item_to_delete)
    {
        var runRemains = DeepDungeonRun.DeleteFloorSet(item_to_delete.Id, item_to_delete.Event!.Id);
        if (this.Presenter.SelectedEncounterId == item_to_delete.Id)
        {
            if (runRemains)
            {
                this.Presenter.OpenEncounter(item_to_delete.Id);
            }
            else
            {
                this.Presenter.HidePanel();
            }
        }

        this.Invalidate();
    }

    private void DeleteEncounter(EncounterListItem item_to_delete)
    {
        if (PlayerEncounterService.DeleteEncounterForEveryone(item_to_delete.Id))
        {
            if (this.Presenter.SelectedEncounterId == item_to_delete.Id)
            {
                this.Presenter.HidePanel();
            }

            this.Invalidate();
        }
    }

    #endregion

    #region Loading

    private void Reload()
    {
        this.LoadedAt = Environment.TickCount64;
        var loadedItems = PlayerEncounterService.GetEncounterListItems()
                                                .Select(ToItem)
                                                .OfType<EncounterListItem>()
                                                .ToList();
        this.AllItems = WithRunGroups(WithEvents(loadedItems));
        this.AppliedQuery = null;
        if (!Enum.IsDefined(this.Config.EncounterFilter))
        {
            this.Config.EncounterFilter = EncounterFilter.AllEncounters;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private static EncounterListItem? ToItem(EncounterListItemDTO saved_encounter)
    {
        var territoryId = (uint)saved_encounter.territory_type_id;
        var hasPlayers = saved_encounter.has_players != 0;
        var rowKey = saved_encounter.id.ToString(CultureInfo.InvariantCulture);
        if (saved_encounter.hunt_train != 0)
        {
            return new EncounterListItem(saved_encounter.id, saved_encounter.created, territoryId, DutyCategory.HuntTrain, saved_encounter.hunt_label ?? HuntTrainLabel.Name, false, hasPlayers, rowKey, IsHuntTrain: true);
        }

        if (saved_encounter.fate_farm != 0)
        {
            return new EncounterListItem(saved_encounter.id, saved_encounter.created, territoryId, DutyCategory.Fate, FateLabel.AllName, false, hasPlayers, rowKey, IsFateFarm: true);
        }

        var isOverworld = saved_encounter.interaction != 0 || saved_encounter.zone_visit != 0;
        if (isOverworld || !Sheets.TerritoryLookup.TryGetValue(territoryId, out var encounterTerritory) || !encounterTerritory.LocationType.IsDuty())
        {
            return null;
        }

        var dutyName = DeepDungeonSets.RunName(territoryId) ?? encounterTerritory.GetName();
        var shownName = string.IsNullOrEmpty(dutyName) ? Language.Unknown : dutyName;
        return new EncounterListItem(saved_encounter.id, saved_encounter.created, territoryId, DutyCategories.Of(territoryId), shownName, saved_encounter.cleared != 0, hasPlayers, rowKey, IsRanked: saved_encounter.ranked != 0);
    }

    private static List<EncounterListItem> WithEvents(List<EncounterListItem> listed_encounters)
    {
        var floorSets = EventsIn(EncounterEventType.DeepDungeonSet, listed_encounters.Where(IsDeepDungeonRun));
        var raids = EventsIn(EncounterEventType.FieldOpRaid, listed_encounters.Where(i => i.Category == DutyCategory.FieldOperation));
        return listed_encounters.SelectMany(i => IsDeepDungeonRun(i) ? floorSets[i.Id].Select(f => AsFloorSet(i, f)) : raids[i.Id].Select(r => AsRaid(i, r)).Prepend(i))
                                .OrderByDescending(i => i.Created)
                                .ToList();
    }

    private static ILookup<int, EncounterEvent> EventsIn(EncounterEventType event_type, IEnumerable<EncounterListItem> listed_encounters)
    {
        return RepositoryContext.EncounterEventRepository.GetEventsInEncounters(event_type, listed_encounters.Select(i => i.Id))
                                                         .ToLookup(e => e.EncounterId);
    }

    private static bool IsDeepDungeonRun(EncounterListItem listed_encounter) => DeepDungeonSets.IsSet(listed_encounter.TerritoryId);

    private static EncounterListItem AsFloorSet(EncounterListItem run, EncounterEvent floor_set)
    {
        return run with
        {
            Created = floor_set.Started,
            DutyName = Sheets.TerritoryLookup.TryGetValue(floor_set.GameId, out var floorSetTerritory) ? floorSetTerritory.GetName() : FieldOpEvents.Name(floor_set),
            IsCleared = floor_set.Cleared && DeepDungeonSets.IsFinalSet(floor_set.GameId),
            RowKey = $"{run.Id}_{floor_set.Id}",
            Event = floor_set,
        };
    }

    private static EncounterListItem AsRaid(EncounterListItem visit, EncounterEvent raid)
    {
        return visit with
        {
            Created = raid.Started,
            Category = DutyCategory.FieldOperationRaid,
            DutyName = FieldOpEvents.Name(raid),
            IsCleared = raid.Cleared,
            RowKey = $"{visit.Id}_{raid.Id}",
            Event = raid,
        };
    }

    private static List<EncounterListItem> WithRunGroups(List<EncounterListItem> listed_encounters)
    {
        return listed_encounters.Select(WithRunGroup)
                                .Where(i => i.GroupedRuns == null || i.GroupedRuns.Latest.EncounterId == i.Id)
                                .ToList();
    }

    private static EncounterListItem WithRunGroup(EncounterListItem listed_encounter)
    {
        var runGroup = listed_encounter.Event == null ? RunGroups.Find(listed_encounter.Id) : null;
        return runGroup == null ? listed_encounter : listed_encounter with { GroupedRuns = runGroup, IsCleared = runGroup.Clears > 0 };
    }

    private void RefreshVisibleItems()
    {
        var query = this.CurrentQuery();
        if (query == this.AppliedQuery)
        {
            return;
        }

        this.AppliedQuery = query;
        var usedCategories = this.ListedItems()
                                 .Where(i => i.HasPlayers)
                                 .Select(i => i.Category)
                                 .Distinct();
        this.FilterCategories = DutyCategories.OtherLast(usedCategories, c => c).ToList();

        var category = this.SelectedCategory();
        var matches = this.CandidateItems(query.Filter)
                          .Where(i => MatchesFilter(i, query.Filter, category) && MatchesSearch(i, query.Search, query.SearchType));
        this.VisibleItems = Sort(matches, query.SortOrder).ToList();

        var pagedQuery = query with { RatingsVersion = 0 };
        if (pagedQuery != this.PagedQuery)
        {
            this.PagedQuery = pagedQuery;
            this.Pager.GoToFirstPage();
        }
    }

    private ListQuery CurrentQuery()
    {
        return new ListQuery(
            this.ActiveFilter(),
            this.Config.EncounterDutyCategoryFilter,
            this.Config.ShowEncounterSearchBox ? this.SearchText.Trim() : string.Empty,
            this.Config.EncounterSearchType,
            this.Config.EncounterSortOrder,
            string.Join(',', this.Config.ExcludedDutyCategories),
            this.Config.ShowFatesInEncounters,
            EncounterRatings.Version);
    }

    private EncounterFilter ActiveFilter() => this.Config.ShowEncounterFilter ? this.Config.EncounterFilter : EncounterFilter.AllEncounters;

    private DutyCategory SelectedCategory()
    {
        return this.FilterCategories.Contains(this.Config.EncounterDutyCategoryFilter) ? this.Config.EncounterDutyCategoryFilter : this.FilterCategories.FirstOrDefault();
    }

    private IEnumerable<EncounterListItem> CandidateItems(EncounterFilter filter)
    {
        return filter == EncounterFilter.ByDutyType ? this.ListedItems() : this.ListedItems().Where(i => !this.Config.ExcludedDutyCategories.Contains(i.Category));
    }

    private IEnumerable<EncounterListItem> ListedItems()
    {
        return this.AllItems.Where(i => !i.IsHuntTrain && (!i.IsFateFarm || this.Config.ShowFatesInEncounters));
    }

    private static bool MatchesFilter(EncounterListItem listed_encounter, EncounterFilter filter, DutyCategory category)
    {
        return filter switch
        {
            EncounterFilter.SoloEncounters => !listed_encounter.HasPlayers,
            EncounterFilter.ClearedEncounters => listed_encounter.HasPlayers && IsShownCleared(listed_encounter),
            EncounterFilter.ByDutyType => listed_encounter.HasPlayers && listed_encounter.Category == category,
            _ => listed_encounter.HasPlayers,
        };
    }

    private static bool MatchesSearch(EncounterListItem listed_encounter, string search, SearchType search_type)
    {
        return search.Length == 0 || PlayerSearchService.Match(listed_encounter.DisplayName, search, search_type);
    }

    private static IEnumerable<EncounterListItem> Sort(IEnumerable<EncounterListItem> matches, EncounterSortOrder sort_order)
    {
        return sort_order switch
        {
            EncounterSortOrder.OldestFirst => matches.OrderBy(i => i.Created),
            EncounterSortOrder.Alphabetical => matches.OrderBy(i => i.DutyName, StringComparer.OrdinalIgnoreCase).ThenByDescending(i => i.Created),
            EncounterSortOrder.FavoritesFirst => matches.OrderByDescending(i => RatingOf(i) == EncounterRating.Favorite).ThenByDescending(i => i.Created),
            EncounterSortOrder.HatedFirst => matches.OrderByDescending(i => RatingOf(i) == EncounterRating.Hated).ThenByDescending(i => i.Created),
            _ => matches.OrderByDescending(i => i.Created),
        };
    }

    private static EncounterRating RatingOf(EncounterListItem listed_encounter)
    {
        if (listed_encounter.IsRaid)
        {
            return EncounterRating.None;
        }

        return listed_encounter.GroupedRuns == null ? EncounterRatings.Of(listed_encounter.Id) : RatingOf(listed_encounter.GroupedRuns);
    }

    private static EncounterRating RatingOf(RunGroup run_group)
    {
        var ratings = run_group.Runs.Select(r => EncounterRatings.Of(r.EncounterId))
                                    .ToList();
        if (ratings.Contains(EncounterRating.Favorite))
        {
            return EncounterRating.Favorite;
        }

        return ratings.Contains(EncounterRating.Hated) ? EncounterRating.Hated : EncounterRating.None;
    }

    private bool IsVisible(int encounter_id) => this.VisibleItems.Any(i => Holds(i, encounter_id));

    private bool IsSelected(EncounterListItem listed_encounter)
    {
        if (listed_encounter.IsRaid)
        {
            return this.Presenter.SelectedEventId == listed_encounter.Event!.Id;
        }

        return Holds(listed_encounter, this.Presenter.SelectedEncounterId) && !this.IsRaidOpen;
    }

    private static bool Holds(EncounterListItem listed_encounter, int encounter_id)
    {
        return listed_encounter.GroupedRuns?.Contains(encounter_id) ?? listed_encounter.Id == encounter_id;
    }

    private static bool IsShownCleared(EncounterListItem listed_encounter) => listed_encounter.IsCleared && ShowsClears(listed_encounter);

    private static bool ShowsClears(EncounterListItem listed_encounter)
    {
        return listed_encounter.IsRaid ? DutySettings.ForRaid(listed_encounter.Event!.GameId).ShowClears : DutySettings.ShowsClears(listed_encounter.TerritoryId);
    }

    private string? LettersOnPage(int page_start, int page_end)
    {
        return LetterRange.Of(this.VisibleItems.Take(page_start..page_end)
                                               .Select(i => i.DutyName)
                                               .ToList());
    }

    #endregion

    #region Nested Classes

    private sealed record EncounterListItem(int Id, long Created, uint TerritoryId, DutyCategory Category, string DutyName, bool IsCleared, bool HasPlayers, string RowKey, EncounterEvent? Event = null, bool IsRanked = false, bool IsHuntTrain = false, RunGroup? GroupedRuns = null, bool IsFateFarm = false)
    {
        #region Properties

        public string DisplayName => this.GroupedRuns != null ? RunGroupLabel.Title(this.GroupedRuns, this.DutyName) + " " + RunGroupLabel.DutyNames(this.GroupedRuns) : PvpModes.WithRanked(this.DutyName, this.IsRanked);

        public bool IsFloorSet => this.Event?.Type == EncounterEventType.DeepDungeonSet;

        public bool IsRaid => this.Event?.Type == EncounterEventType.FieldOpRaid;

        #endregion
    }

    private readonly record struct ListQuery(EncounterFilter Filter, DutyCategory Category, string Search, SearchType SearchType, EncounterSortOrder SortOrder, string Excluded, bool ShowsFates, int RatingsVersion);

    #endregion
}
