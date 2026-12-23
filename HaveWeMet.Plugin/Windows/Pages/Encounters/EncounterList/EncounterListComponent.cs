using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class EncounterListComponent : ComponentBase
{
    #region Fields

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;
    private const string OpenEncounterLabel = "Open encounter";
    private const string DeleteEncounterQuestion = "Delete this Encounter? This will delete it for everyone who was in it.";
    private readonly IMainPresenter Presenter;
    private readonly ConfirmPrompt DeletePrompt = new("##EncounterListDeletePrompt");
    private List<EncounterListItem> AllItems = [];
    private List<EncounterListItem> VisibleItems = [];
    private List<DutyCategory> FilterCategories = [];
    private static readonly EncounterFilter[] FilterOrder = [EncounterFilter.AllEncounters, EncounterFilter.ByDutyType, EncounterFilter.ClearedEncounters, EncounterFilter.SoloEncounters];
    private long LoadedAt;
    private string SearchText = string.Empty;
    private ListQuery? AppliedQuery;
    private int LastShownEncounterId;
    private ListQuery? PagedQuery;
    private readonly ListPager Pager = new("###EncounterList");

    #endregion

    #region Properties

    private bool IsRaidOpen => this.Presenter.SelectedEventId != 0 &&
                               this.AllItems.Any(i => i.IsRaid &&
                                                      i.Event!.Id == this.Presenter.SelectedEventId);

    private bool ShowsTimeLine => this.Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => this.ShowsTimeLine ?ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    private float ItemHeight => this.DateLineHeight + DefaultTagLabel.RowHeight;

    #endregion

    #region Constructors

    public EncounterListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Methods

    public void Invalidate() => this.LoadedAt = 0;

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
            var filter = this.Config.EncounterFilter;
            if (this.DrawFilterChoices(ref filter))
            {
                this.Config.EncounterFilter = filter;
                ServiceContext.ConfigService.SaveConfig(this.Config);
            }
        }

        if (this.ActiveFilter() == EncounterFilter.ByDutyType && this.FilterCategories.Count != 0)
        {
            var options = this.FilterCategories.Select(c => new Helper.IconOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                               .ToList();
            var selectedId = (int)this.SelectedCategory();
            if (Helper.IconCombo("###EncounterList_DutyType", options, ref selectedId))
            {
                this.Config.EncounterDutyCategoryFilter = (DutyCategory)selectedId;
                ServiceContext.ConfigService.SaveConfig(this.Config);
            }
        }

        if (this.Config.ShowEncounterSearchBox)
        {
            ImGui.SetNextItemWidth(-1);
            Helper.GlassSearch("###EncounterList_Search", Language.SearchEncounters, ref this.SearchText, MaxSearchLength);
        }

        this.RefreshVisibleItems();
        this.Pager.DrawList(this.VisibleItems.Count, this.Config.EncounterListPageSize, this.DrawRows, this.Config.EncounterSortOrder == EncounterSortOrder.Alphabetical ? this.LettersOnPage : null);
    }

    private void Reload()
    {
        this.LoadedAt = Environment.TickCount64;
        this.AllItems = WithRunGroups(WithEvents(PlayerEncounterService.GetEncounterListItems()
            .Select(ToItem)
            .OfType<EncounterListItem>()
            .Where(i => !(i.Category == DutyCategory.ZoneVisit))
            .ToList()));
        this.AppliedQuery = null;

        if (Enum.IsDefined(this.Config.EncounterFilter))
        {
            return;
        }

        this.Config.EncounterFilter = EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private static EncounterListItem? ToItem(EncounterListItemDTO saved_encounter)
    {
        var territoryId = (uint)saved_encounter.territory_type_id;
        if (saved_encounter.hunt_train != 0)
        {
            return new(
            saved_encounter.id,
            saved_encounter.created,
            territoryId,
            DutyCategory.HuntTrain,
            saved_encounter.hunt_label ?? HuntTrainLabel.Name,
            LocationType.Overworld,
            false,
            saved_encounter.has_players != 0,
            saved_encounter.id.ToString(CultureInfo.InvariantCulture),
            IsHuntTrain: true);
        }

        if (saved_encounter.fate_farm != 0)
        {
            return new(
            saved_encounter.id,
            saved_encounter.created,
            territoryId,
            DutyCategory.Fate,
            FateLabel.AllName,
            LocationType.Overworld,
            false,
            saved_encounter.has_players != 0,
            saved_encounter.id.ToString(CultureInfo.InvariantCulture),
            IsFateFarm: true);
        }

        if (saved_encounter.interaction != 0)
        {
            return null;
        }

        if (saved_encounter.zone_visit != 0)
        {
            return new(
            saved_encounter.id,
            saved_encounter.created,
            territoryId,
            DutyCategory.ZoneVisit,
            ZoneVisitNames.Name(territoryId, saved_encounter.ward),
            LocationType.Overworld,
            false,
            saved_encounter.has_players != 0,
            saved_encounter.id.ToString(CultureInfo.InvariantCulture));
        }

        if (!Sheets.TerritoryLookup.TryGetValue(territoryId, out var encounterTerritory) || !encounterTerritory.LocationType.IsDuty())
        {
            return null;
        }

        var dutyName = DeepDungeonSets.RunName(territoryId) ?? encounterTerritory.GetName();
        return new EncounterListItem(
            saved_encounter.id,
            saved_encounter.created,
            territoryId,
            DutyCategories.Of(territoryId),
            string.IsNullOrEmpty(dutyName) ? Language.Unknown : dutyName,
            encounterTerritory.LocationType,
            saved_encounter.cleared != 0,
            saved_encounter.has_players != 0,
            saved_encounter.id.ToString(CultureInfo.InvariantCulture),
            IsRanked: saved_encounter.ranked != 0);
    }

    private static List<EncounterListItem> WithEvents(List<EncounterListItem> items)
    {
        var floorSets = EventsIn(EncounterEventType.DeepDungeonSet, items.Where(IsRun));
        var raids = EventsIn(EncounterEventType.FieldOpRaid, items.Where(i => i.Category == DutyCategory.FieldOperation));
        return items
            .SelectMany(i => floorSets.Contains(i.Id)
                ? floorSets[i.Id].Select(f => AsFloorSet(i, f))
                : IsRun(i) ? [] : raids[i.Id].Select(r => AsRaid(i, r))
                                             .Prepend(i))
            .OrderByDescending(i => i.Created)
            .ToList();
    }

    private static List<EncounterListItem> WithRunGroups(List<EncounterListItem> items)
    {
        return items
        .Select(WithRunGroup)
        .Where(i => i.GroupedRuns == null ||
                    i.GroupedRuns.Latest.EncounterId == i.Id)
        .ToList();
    }

    private static EncounterListItem WithRunGroup(EncounterListItem listed_encounter)
    {
        return listed_encounter.Event == null &&
               RunGroups.Find(listed_encounter.Id) is { } runGroup ? listed_encounter with { GroupedRuns = runGroup, IsCleared = runGroup.Clears > 0 } : listed_encounter;
    }

    private static ILookup<int, EncounterEvent> EventsIn(EncounterEventType type, IEnumerable<EncounterListItem> items)
    {
        return RepositoryContext.EncounterEventRepository.GetEventsInEncounters(type, items.Select(i => i.Id)).ToLookup(e => e.EncounterId);
    }

    private static bool IsRun(EncounterListItem listed_encounter) => DeepDungeonSets.IsSet(listed_encounter.TerritoryId);

    private static EncounterListItem AsFloorSet(EncounterListItem run, EncounterEvent floor_set)
    {
        return run with
        {
            Created = floor_set.Started,
            DutyName = Sheets.TerritoryLookup.TryGetValue(floor_set.GameId, out var floorSetTerritory) ? floorSetTerritory.GetName() : FieldOpEvents.Name(floor_set),
            IsCleared = floor_set.Cleared &&
                        DeepDungeonSets.IsFinalSet(floor_set.GameId),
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

    private void RefreshVisibleItems()
    {
        var query = this.CurrentQuery();
        if (query == this.AppliedQuery)
        {
            return;
        }

        this.AppliedQuery = query;
        this.FilterCategories = DutyCategories.OtherLast(this.ListedItems().Where(i => i.HasPlayers)
                                                                           .Select(i => i.Category)
                                                                           .Distinct(), category => category).ToList();
        var category = this.SelectedCategory();
        var matches = this.CandidateItems(query.Filter).Where(i => MatchesFilter(i, query.Filter, category) &&
                                                                   MatchesSearch(i, query.Search, query.SearchType));
        this.VisibleItems = Sort(matches, query.SortOrder).ToList();

        var pagedQuery = query with { RatingsVersion = 0 };
        if (pagedQuery == this.PagedQuery)
        {
            return;
        }

        this.PagedQuery = pagedQuery;
        this.Pager.GoToFirstPage();
    }

    private IEnumerable<EncounterListItem> CandidateItems(EncounterFilter filter)
    {
        if (filter == EncounterFilter.ByDutyType)
        {
            return this.ListedItems();
        }

        var excluded = this.Config.ExcludedDutyCategories.ToHashSet();
        return this.ListedItems().Where(i => !excluded.Contains(i.Category));
    }

    private IEnumerable<EncounterListItem> ListedItems() =>
        this.AllItems.Where(i => !i.IsHuntTrain &&
                                 (!i.IsFateFarm ||
                                  this.Config.ShowFatesInEncounters));

    private ListQuery CurrentQuery()
    {
        return new(
        this.ActiveFilter(),
        this.Config.EncounterDutyCategoryFilter,
        this.Config.ShowEncounterSearchBox ? this.SearchText.Trim() : string.Empty,
        this.Config.EncounterSearchType,
        this.Config.EncounterSortOrder,
        string.Join(',', this.Config.ExcludedDutyCategories),
        this.Config.ShowFatesInEncounters,
        EncounterRatings.Version);
    }

    private static IEnumerable<EncounterListItem> Sort(IEnumerable<EncounterListItem> items, EncounterSortOrder sort_order)
    {
        return sort_order switch
        {
            EncounterSortOrder.OldestFirst => items.OrderBy(i => i.Created),
            EncounterSortOrder.Alphabetical => items.OrderBy(i => i.DutyName, StringComparer.OrdinalIgnoreCase)
                                                    .ThenByDescending(i => i.Created),
            EncounterSortOrder.FavoritesFirst => items.OrderByDescending(i => RatingOf(i) == EncounterRating.Favorite)
                                                      .ThenByDescending(i => i.Created),
            EncounterSortOrder.HatedFirst => items.OrderByDescending(i => RatingOf(i) == EncounterRating.Hated)
                                                  .ThenByDescending(i => i.Created),
            _ => items.OrderByDescending(i => i.Created),
        };
    }

    private EncounterFilter ActiveFilter() => this.Config.ShowEncounterFilter ? this.Config.EncounterFilter : EncounterFilter.AllEncounters;

    private static bool MatchesFilter(EncounterListItem listed_encounter, EncounterFilter filter, DutyCategory category)
    {
        return listed_encounter.HasPlayers == (filter != EncounterFilter.SoloEncounters) &&
               MatchesChosenFilter(listed_encounter, filter, category);
    }

    private static bool MatchesChosenFilter(EncounterListItem listed_encounter, EncounterFilter filter, DutyCategory category)
    {
        return filter switch
        {
            EncounterFilter.ClearedEncounters => IsShownCleared(listed_encounter),
            EncounterFilter.ByDutyType => listed_encounter.Category == category,
            _ => true,
        };
    }

    private DutyCategory SelectedCategory()
    {
        return this.FilterCategories.Contains(this.Config.EncounterDutyCategoryFilter) ? this.Config.EncounterDutyCategoryFilter : this.FilterCategories.FirstOrDefault();
    }

    private static bool MatchesSearch(EncounterListItem listed_encounter, string search, SearchType search_type)
    {
        return search.Length == 0 ||
               PlayerSearchService.Match(listed_encounter.DisplayName, search, search_type);
    }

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

        if (this.VisibleItems.Where((e, i) => this.IsSelected(e) &&
                                              this.Pager.IsOnPage(i, this.Config.EncounterListPageSize))
                             .Any())
        {
            return;
        }

        var selectedIndex = this.VisibleItems.FindIndex(this.IsSelected);
        if (selectedIndex >= 0)
        {
            this.Pager.GoToItem(selectedIndex, this.Config.EncounterListPageSize);
        }
    }

    private void ListEncounter(int selected_id)
    {
        if (this.IsVisible(selected_id) || !this.AllItems.Any(i => i.Holds(selected_id)))
        {
            return;
        }

        this.SearchText = string.Empty;
        this.RefreshVisibleItems();
        if (this.IsVisible(selected_id))
        {
            return;
        }

        this.Config.EncounterFilter = this.IsSolo(selected_id) ? EncounterFilter.SoloEncounters : EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.RefreshVisibleItems();
    }

    private bool IsSolo(int encounter_id) => this.AllItems.Any(i => i.Holds(encounter_id) &&
                                                                    !i.HasPlayers);

    private bool IsVisible(int encounter_id) => this.VisibleItems.Any(i => i.Holds(encounter_id));

    private bool DrawFilterChoices(ref EncounterFilter filter)
    {
        var labels = FilterOrder.Select(c => LanguageLookup.TextOf(c.ToString()))
                                .ToArray();
        var selected = Math.Max(Array.IndexOf(FilterOrder, filter), 0);
        if (this.Config.ShowEncounterCountInFilter)
        {
            labels[selected] = $"{labels[selected]} ({this.VisibleItems.Count.ToString("N0", CultureInfo.CurrentCulture)})";
        }

        if (!Helper.Combo("###EncounterList_Filter", ref selected, labels, -1, false))
        {
            return false;
        }

        filter = FilterOrder[selected];
        return true;
    }

    private string? LettersOnPage(int page_start, int page_end)
    {
        return LetterRange.Of(this.VisibleItems.Take(page_start..page_end)
                                               .Select(i => i.DutyName)
                                               .ToList());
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
            for (var index = page_start + clipper.DisplayStart; index < page_start + clipper.DisplayEnd &&
                                                                index < this.VisibleItems.Count; index++)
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

        if (listed_encounter.GroupedRuns is { } runGroup)
        {
            RunGroupLabel.Pill(runGroup, listed_encounter.DutyName);
        }
        else if (listed_encounter.IsHuntTrain)
        {
            HuntTrainLabel.Pill(listed_encounter.DutyName);
        }
        else if (listed_encounter.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (listed_encounter.Event is { } encounterEvent &&
                 FieldOpEvents.TagTypeOf(encounterEvent.Type) is { } eventTagType)
        {
            DefaultTagLabel.Default(eventTagType, encounterEvent.GameId, listed_encounter.DutyName);
        }
        else if (listed_encounter.IsRanked)
        {
            DefaultTagLabel.Map(listed_encounter.TerritoryId, listed_encounter.DutyName, listed_encounter.IsRanked);
        }
        else
        {
            DefaultTagLabel.Duty(listed_encounter.TerritoryId, listed_encounter.DutyName);
        }

        if (IsShownCleared(listed_encounter))
        {
            ClearedMark.DrawInPillRow(listed_encounter.TerritoryId);
        }

        ImGui.SetCursorScreenPos(nextRowStart);
    }

    private static EncounterRating RatingOf(EncounterListItem listed_encounter)
    {
        return listed_encounter.IsRaid ? EncounterRating.None : listed_encounter.GroupedRuns is { } runGroup ? RatingOf(runGroup) : EncounterRatings.Of(listed_encounter.Id);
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

    private bool IsSelected(EncounterListItem listed_encounter)
    {
        return listed_encounter.IsRaid
        ? this.Presenter.SelectedEventId == listed_encounter.Event!.Id
        : listed_encounter.Holds(this.Presenter.SelectedEncounterId) &&
          !this.IsRaidOpen;
    }

    private void ToggleOpen(EncounterListItem clicked_item)
    {
        var isOpen = this.IsSelected(clicked_item) &&
                     (clicked_item.GroupedRuns == null ||
                      this.Presenter.IsRunGroupOpen);
        if (isOpen && this.Config.PanelType == PanelType.Encounter)
        {
            this.Presenter.CloseEncounter();
            return;
        }

        this.Open(clicked_item);
    }

    private void Open(EncounterListItem item_to_open)
    {
        if (item_to_open.IsRaid)
        {
            this.Presenter.OpenEvent(item_to_open.Event!);
        }
        else if (item_to_open.GroupedRuns is { } runGroup)
        {
            this.Presenter.OpenRunGroup(runGroup);
        }
        else
        {
            this.Presenter.OpenEncounter(item_to_open.Id);
        }
    }

    private static string MenuId(EncounterListItem listed_encounter)
    {
        return $"###EncounterListMenu_{listed_encounter.RowKey}";
    }

    private void DrawItemMenu(EncounterListItem clicked_item)
    {
        using var popup = GlassMenu.Begin(MenuId(clicked_item));
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(OpenEncounterLabel, FontAwesomeIcon.FolderOpen))
        {
            this.Open(clicked_item);
        }

        if (clicked_item.GroupedRuns != null)
        {
            return;
        }

        var isInProgress = ServiceContext.EncounterService.CurrentEncounter?.Id == clicked_item.Id;
        using var disabled = ImRaii.Disabled(isInProgress);
        if (!clicked_item.IsFloorSet && ShowsClears(clicked_item))
        {
            var label = clicked_item.IsCleared ? Language.MarkAsNotCleared : Language.MarkAsCleared;
            if (GlassMenu.Item(label, clicked_item.IsCleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check) &&
                SetCleared(clicked_item, !clicked_item.IsCleared))
            {
                this.Invalidate();
                if (this.IsSelected(clicked_item))
                {
                    this.Open(clicked_item);
                }
            }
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
            this.DeletePrompt.AskToDeleteOrBatch(DeleteEncounterQuestion, ConfirmPrompt.EncountersName, () => this.DeleteEncounter(clicked_item), () => this.Presenter.OpenBatchDelete(DeletionType.DeleteEncounters));
        }
    }

    private static bool IsShownCleared(EncounterListItem listed_encounter)
    {
        return listed_encounter.IsCleared &&
               ShowsClears(listed_encounter);
    }

    private static bool ShowsClears(EncounterListItem listed_encounter)
    {
        return !listed_encounter.IsHuntTrain &&
               listed_encounter.IsRaid ? DutySettings.ForRaid(listed_encounter.Event!.GameId).ShowClears : DutySettings.ShowsClears(listed_encounter.TerritoryId);
    }

    private static bool SetCleared(EncounterListItem changed_item, bool is_cleared)
    {
        if (!changed_item.IsRaid)
        {
            return PlayerEncounterService.SetEncounterCleared(changed_item.Id, is_cleared);
        }

        FieldOpEvents.SetCleared(changed_item.Event!.Id, is_cleared);
        return true;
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
        if (!PlayerEncounterService.DeleteEncounterForEveryone(item_to_delete.Id))
        {
            return;
        }

        if (this.Presenter.SelectedEncounterId == item_to_delete.Id)
        {
            this.Presenter.HidePanel();
        }

        this.Invalidate();
    }

    private string TimeLine(long created)
    {
        return this.Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeSpan() : EncounterFormat.LocalTime(created);
    }

    #endregion

    #region Nested Classes

    private sealed record EncounterListItem(int Id, long Created, uint TerritoryId, DutyCategory Category, string DutyName, LocationType Type, bool IsCleared, bool HasPlayers, string RowKey, EncounterEvent? Event = null, bool IsRanked = false, bool IsHuntTrain = false, RunGroup? GroupedRuns = null, bool IsFateFarm = false)
    {
        #region Properties

        public string DisplayName => this.GroupedRuns != null ? RunGroupLabel.Title(this.GroupedRuns, this.DutyName) + " " + RunGroupLabel.DutyNames(this.GroupedRuns) : PvpModes.WithRanked(this.DutyName, this.IsRanked);

        public bool IsFloorSet => this.Event?.Type == EncounterEventType.DeepDungeonSet;

        public bool IsRaid => this.Event?.Type == EncounterEventType.FieldOpRaid;

        #endregion

        #region Methods

        public bool Holds(int encounter_id)
        {
            return this.GroupedRuns?.Contains(encounter_id) ?? this.Id == encounter_id;
        }

        #endregion
    }

    private readonly record struct ListQuery(EncounterFilter Filter, DutyCategory Category, string Search, SearchType SearchType, EncounterSortOrder SortOrder, string Excluded, bool ShowsFates, int RatingsVersion);

    #endregion
}
