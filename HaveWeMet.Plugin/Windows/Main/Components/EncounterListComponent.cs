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

public class EncounterListComponent : ViewComponent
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

    private bool IsRaidOpen => this.Presenter.SelectedEventId != 0 && this.AllItems.Any(item => item.IsRaid && item.Event!.Id == this.Presenter.SelectedEventId);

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
        this.ReloadWhenStale();
        this.RefreshVisibleItems();
        this.ShowSelectedEncounter();
        this.DrawFilterCombo();
        this.DrawDutyTypeCombo();
        this.DrawSearchBox();
        this.RefreshVisibleItems();
        this.Pager.DrawList(this.VisibleItems.Count, this.Config.EncounterListPageSize, this.DrawRows, this.Config.EncounterSortOrder == EncounterSortOrder.Alphabetical ? this.LettersOnPage : null);
    }

    private void ReloadWhenStale()
    {
        var isFresh = this.LoadedAt != 0 && Environment.TickCount64 - this.LoadedAt < ReloadIntervalMs;
        if (!isFresh)
        {
            this.Reload();
        }
    }

    private void Reload()
    {
        this.LoadedAt = Environment.TickCount64;
        this.AllItems = WithFarms(WithEvents(PlayerEncounterService.GetEncounterListRows()
            .Select(ToItem)
            .OfType<EncounterListItem>()
            .Where(item => !IsOverworldItem(item))
            .ToList()));
        this.AppliedQuery = null;
        this.ResetUnknownFilter();
    }

    private static EncounterListItem? ToItem(EncounterListRow row)
    {
        var territoryId = (uint)row.territory_type_id;
        if (row.hunt_train != 0)
        {
            return HuntTrainItem(row, territoryId);
        }

        if (row.fate_farm != 0)
        {
            return FateItem(row, territoryId);
        }

        if (row.interaction != 0)
        {
            return null;
        }

        if (row.zone_visit != 0)
        {
            return ZoneVisitItem(row, territoryId);
        }

        if (!Sheets.Locations.TryGetValue(territoryId, out var location) || !location.LocationType.IsDuty())
        {
            return null;
        }

        var dutyName = DeepDungeonSets.RunName(territoryId) ?? location.GetName();
        return new EncounterListItem(
            row.id,
            row.created,
            territoryId,
            DutyCategories.Of(territoryId),
            string.IsNullOrEmpty(dutyName) ? PanelLabels.UnknownDuty : dutyName,
            location.LocationType,
            row.cleared != 0,
            row.has_players != 0,
            row.id.ToString(CultureInfo.InvariantCulture),
            IsRanked: row.ranked != 0);
    }

    private static bool IsOverworldItem(EncounterListItem item) => item.Category == DutyCategory.ZoneVisit;

    private static EncounterListItem HuntTrainItem(EncounterListRow row, uint territoryId) => new(
        row.id,
        row.created,
        territoryId,
        DutyCategory.HuntTrain,
        row.hunt_label ?? HuntTrainLabel.Name,
        LocationType.Overworld,
        false,
        row.has_players != 0,
        row.id.ToString(CultureInfo.InvariantCulture),
        IsHuntTrain: true);

    private static EncounterListItem FateItem(EncounterListRow row, uint territoryId) => new(
        row.id,
        row.created,
        territoryId,
        DutyCategory.Fate,
        FateLabel.AllName,
        LocationType.Overworld,
        false,
        row.has_players != 0,
        row.id.ToString(CultureInfo.InvariantCulture),
        IsFateFarm: true);

    private static EncounterListItem ZoneVisitItem(EncounterListRow row, uint territoryId) => new(
        row.id,
        row.created,
        territoryId,
        DutyCategory.ZoneVisit,
        ZoneVisitNames.Name(territoryId, row.ward),
        LocationType.Overworld,
        false,
        row.has_players != 0,
        row.id.ToString(CultureInfo.InvariantCulture));

    private static List<EncounterListItem> WithEvents(List<EncounterListItem> items)
    {
        var floorSets = EventsIn(EncounterEventType.DeepDungeonSet, items.Where(IsRun));
        var raids = EventsIn(EncounterEventType.FieldOpRaid, items.Where(item => item.Category == DutyCategory.FieldOperation));
        return items
            .SelectMany(item => floorSets.Contains(item.Id)
                ? floorSets[item.Id].Select(floorSet => AsFloorSet(item, floorSet))
                : IsRun(item) ? [] : raids[item.Id].Select(raid => AsRaid(item, raid)).Prepend(item))
            .OrderByDescending(item => item.Created)
            .ToList();
    }

    private static List<EncounterListItem> WithFarms(List<EncounterListItem> items) => items
        .Select(WithFarm)
        .Where(item => item.Farm == null || item.Farm.Latest.EncounterId == item.Id)
        .ToList();

    private static EncounterListItem WithFarm(EncounterListItem item) =>
        item.Event == null && FarmParties.Find(item.Id) is { } farm ? item with { Farm = farm, IsCleared = farm.Clears > 0 } : item;

    private static ILookup<int, EncounterEvent> EventsIn(EncounterEventType type, IEnumerable<EncounterListItem> items) =>
        RepositoryContext.EncounterEventRepository.GetEventsInEncounters(type, items.Select(item => item.Id)).ToLookup(encounterEvent => encounterEvent.EncounterId);

    private static bool IsRun(EncounterListItem item) => DeepDungeonSets.IsSet(item.TerritoryId);

    private static EncounterListItem AsFloorSet(EncounterListItem run, EncounterEvent floorSet) => run with
    {
        Created = floorSet.Started,
        DutyName = Sheets.Locations.TryGetValue(floorSet.GameId, out var location) ? location.GetName() : FieldOpEvents.Name(floorSet),
        IsCleared = floorSet.Cleared && DeepDungeonSets.IsFinalSet(floorSet.GameId),
        RowKey = $"{run.Id}_{floorSet.Id}",
        Event = floorSet,
    };

    private static EncounterListItem AsRaid(EncounterListItem visit, EncounterEvent raid) => visit with
    {
        Created = raid.Started,
        Category = DutyCategory.FieldOperationRaid,
        DutyName = FieldOpEvents.Name(raid),
        IsCleared = raid.Cleared,
        RowKey = $"{visit.Id}_{raid.Id}",
        Event = raid,
    };

    private void ResetUnknownFilter()
    {
        if (Enum.IsDefined(this.Config.EncounterFilter))
        {
            return;
        }

        this.Config.EncounterFilter = EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void RefreshVisibleItems()
    {
        var query = this.CurrentQuery();
        if (query == this.AppliedQuery)
        {
            return;
        }

        this.AppliedQuery = query;
        this.FilterCategories = DutyCategories.OtherLast(this.ListedItems().Where(item => item.HasPlayers).Select(item => item.Category).Distinct(), category => category).ToList();
        var category = this.SelectedCategory();
        var matches = this.CandidateItems(query.Filter).Where(item => MatchesFilter(item, query.Filter, category) && MatchesSearch(item, query.Search, query.SearchType));
        this.VisibleItems = Sort(matches, query.SortOrder).ToList();
        this.GoToFirstPageWhenChanged(query);
    }

    private void GoToFirstPageWhenChanged(ListQuery query)
    {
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
        return this.ListedItems().Where(item => !excluded.Contains(item.Category));
    }

    private IEnumerable<EncounterListItem> ListedItems() =>
        this.AllItems.Where(item => !item.IsHuntTrain && (!item.IsFateFarm || this.Config.ShowFatesInEncounters));

    private ListQuery CurrentQuery() => new(
        this.ActiveFilter(),
        this.Config.EncounterDutyCategoryFilter,
        this.ActiveSearch(),
        this.Config.EncounterSearchType,
        this.Config.EncounterSortOrder,
        string.Join(',', this.Config.ExcludedDutyCategories),
        this.Config.ShowFatesInEncounters,
        EncounterRatings.Version);

    private static IEnumerable<EncounterListItem> Sort(IEnumerable<EncounterListItem> items, EncounterSortOrder sortOrder) => sortOrder switch
    {
        EncounterSortOrder.OldestFirst => items.OrderBy(item => item.Created),
        EncounterSortOrder.Alphabetical => items.OrderBy(item => item.DutyName, StringComparer.OrdinalIgnoreCase).ThenByDescending(item => item.Created),
        EncounterSortOrder.FavoritesFirst => items.OrderByDescending(item => RatingOf(item) == EncounterRating.Favorite).ThenByDescending(item => item.Created),
        EncounterSortOrder.HatedFirst => items.OrderByDescending(item => RatingOf(item) == EncounterRating.Hated).ThenByDescending(item => item.Created),
        _ => items.OrderByDescending(item => item.Created),
    };

    private EncounterFilter ActiveFilter() =>
        this.Config.ShowEncounterFilter ? this.Config.EncounterFilter : EncounterFilter.AllEncounters;

    private string ActiveSearch() =>
        this.Config.ShowEncounterSearchBox ? this.SearchText.Trim() : string.Empty;

    private static bool MatchesFilter(EncounterListItem item, EncounterFilter filter, DutyCategory category) =>
        item.HasPlayers == (filter != EncounterFilter.SoloEncounters) && MatchesChosenFilter(item, filter, category);

    private static bool MatchesChosenFilter(EncounterListItem item, EncounterFilter filter, DutyCategory category) => filter switch
    {
        EncounterFilter.ClearedEncounters => IsShownCleared(item),
        EncounterFilter.ByDutyType => item.Category == category,
        _ => true,
    };

    private DutyCategory SelectedCategory() =>
        this.FilterCategories.Contains(this.Config.EncounterDutyCategoryFilter) ? this.Config.EncounterDutyCategoryFilter : this.FilterCategories.FirstOrDefault();

    private static bool MatchesSearch(EncounterListItem item, string search, SearchType searchType) =>
        search.Length == 0 || PlayerSearchService.Match(item.DisplayName, search, searchType);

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
        this.GoToSelectedPage();
    }

    private void GoToSelectedPage()
    {
        if (this.VisibleItems.Where((item, index) => this.IsSelected(item) && this.Pager.IsOnPage(index, this.Config.EncounterListPageSize)).Any())
        {
            return;
        }

        var selectedIndex = this.VisibleItems.FindIndex(this.IsSelected);
        if (selectedIndex >= 0)
        {
            this.Pager.GoToItem(selectedIndex, this.Config.EncounterListPageSize);
        }
    }

    private void ListEncounter(int selectedId)
    {
        if (this.IsVisible(selectedId) || !this.IsKnown(selectedId))
        {
            return;
        }

        this.SearchText = string.Empty;
        this.RefreshVisibleItems();
        if (this.IsVisible(selectedId))
        {
            return;
        }

        this.Config.EncounterFilter = this.IsSolo(selectedId) ? EncounterFilter.SoloEncounters : EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.RefreshVisibleItems();
    }

    private bool IsSolo(int encounterId) => this.AllItems.Any(item => item.Holds(encounterId) && !item.HasPlayers);

    private bool IsVisible(int encounterId) => this.VisibleItems.Any(item => item.Holds(encounterId));

    private bool IsKnown(int encounterId) => this.AllItems.Any(item => item.Holds(encounterId));

    private void DrawFilterCombo()
    {
        if (!this.Config.ShowEncounterFilter)
        {
            return;
        }

        var filter = this.Config.EncounterFilter;
        if (!this.DrawFilterChoices(ref filter))
        {
            return;
        }

        this.Config.EncounterFilter = filter;
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private bool DrawFilterChoices(ref EncounterFilter filter)
    {
        var labels = FilterOrder.Select(choice => Utils.GetLoc(choice.ToString())).ToArray();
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

    private void DrawSearchBox()
    {
        if (!this.Config.ShowEncounterSearchBox)
        {
            return;
        }

        ImGui.SetNextItemWidth(-1);
        Helper.GlassSearch("###EncounterList_Search", PanelLabels.SearchEncounters, ref this.SearchText, MaxSearchLength);
    }

    private void DrawDutyTypeCombo()
    {
        if (this.ActiveFilter() != EncounterFilter.ByDutyType || this.FilterCategories.Count == 0)
        {
            return;
        }

        var options = this.FilterCategories.Select(category => new Helper.IconOption((int)category, DutyCategories.Name(category), DutyCategories.Icon(category))).ToList();
        var selectedId = (int)this.SelectedCategory();
        if (!Helper.IconCombo("###EncounterList_DutyType", options, ref selectedId))
        {
            return;
        }

        this.Config.EncounterDutyCategoryFilter = (DutyCategory)selectedId;
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private string? LettersOnPage(int pageStart, int pageEnd) =>
        LetterRange.Of(this.VisibleItems.Take(pageStart..pageEnd).Select(item => item.DutyName).ToList());

    private void DrawRows(int pageStart, int rowCount)
    {
        if (this.VisibleItems.Count == 0)
        {
            ImGui.TextUnformatted(PanelLabels.NoEncounters);
            return;
        }

        using var clipper = new ListClipper(rowCount);
        while (clipper.Step())
        {
            this.Pager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = pageStart + clipper.DisplayStart; index < pageStart + clipper.DisplayEnd && index < this.VisibleItems.Count; index++)
            {
                this.DrawItem(this.VisibleItems[index]);
                this.DrawItemMenu(this.VisibleItems[index]);
            }
        }
    }

    private void DrawItem(EncounterListItem item)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(item.TerritoryId), IsShownCleared(item));

        var isSelected = this.IsSelected(item);
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###EncounterListRow_{item.RowKey}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), this.ItemHeight)))
        {
            this.ToggleOpen(item);
        }

        GlassMenu.OpenOnRightClick(MenuId(item));

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (this.ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), this.TimeLine(item.Created));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, this.DateLineHeight));
        RatingMark.DrawBefore(RatingOf(item));

        if (item.Farm is { } farm)
        {
            FarmPartyLabel.Pill(farm, item.DutyName);
        }
        else if (item.IsHuntTrain)
        {
            HuntTrainLabel.Pill(item.DutyName);
        }
        else if (item.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (item.Event is { } encounterEvent && FieldOpEvents.TagTypeOf(encounterEvent.Type) is { } eventTagType)
        {
            DefaultTagLabel.Default(eventTagType, encounterEvent.GameId, item.DutyName);
        }
        else if (item.IsRanked)
        {
            DefaultTagLabel.Map(item.TerritoryId, item.DutyName, item.IsRanked);
        }
        else
        {
            DefaultTagLabel.Duty(item.TerritoryId, item.DutyName);
        }

        if (IsShownCleared(item))
        {
            ClearedMark.DrawInPillRow(item.TerritoryId);
        }

        ImGui.SetCursorScreenPos(nextRowStart);
    }

    private static EncounterRating RatingOf(EncounterListItem item) => item.IsRaid ? EncounterRating.None : item.Farm is { } farm ? RatingOf(farm) : EncounterRatings.Of(item.Id);

    private static EncounterRating RatingOf(FarmParty farm)
    {
        var ratings = farm.Runs.Select(run => EncounterRatings.Of(run.EncounterId)).ToList();
        if (ratings.Contains(EncounterRating.Favorite))
        {
            return EncounterRating.Favorite;
        }

        return ratings.Contains(EncounterRating.Hated) ? EncounterRating.Hated : EncounterRating.None;
    }

    private bool IsSelected(EncounterListItem item) => item.IsRaid
        ? this.Presenter.SelectedEventId == item.Event!.Id
        : item.Holds(this.Presenter.SelectedEncounterId) && !this.IsRaidOpen;

    private void ToggleOpen(EncounterListItem item)
    {
        var isOpen = this.IsSelected(item) && (item.Farm == null || this.Presenter.IsFarmOpen);
        if (isOpen && this.Config.PanelType == PanelType.Encounter)
        {
            this.Presenter.CloseEncounter();
            return;
        }

        this.Open(item);
    }

    private void Open(EncounterListItem item)
    {
        if (item.IsRaid)
        {
            this.Presenter.OpenEvent(item.Event!);
        }
        else if (item.Farm is { } farm)
        {
            this.Presenter.OpenFarm(farm);
        }
        else
        {
            this.Presenter.OpenEncounter(item.Id);
        }
    }

    private static string MenuId(EncounterListItem item) => $"###EncounterListMenu_{item.RowKey}";

    private void DrawItemMenu(EncounterListItem item)
    {
        using var popup = GlassMenu.Begin(MenuId(item));
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(OpenEncounterLabel, FontAwesomeIcon.FolderOpen))
        {
            this.Open(item);
        }

        if (item.Farm != null)
        {
            return;
        }

        var isInProgress = ServiceContext.EncounterService.CurrentEncounter?.Id == item.Id;
        using var disabled = ImRaii.Disabled(isInProgress);
        if (!item.IsFloorSet && ShowsClears(item))
        {
            this.DrawClearedItem(item);
        }

        if (item.IsFloorSet)
        {
            this.DrawDeleteFloorSetItem(item);
        }
        else if (!item.IsRaid && GlassMenu.Item(PanelLabels.DeleteEncounter, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDeleteOrBatch(DeleteEncounterQuestion, ConfirmPrompt.EncountersName, () => this.DeleteEncounter(item), () => this.Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));
        }
    }

    private static bool IsShownCleared(EncounterListItem item) => item.IsCleared && ShowsClears(item);

    private static bool ShowsClears(EncounterListItem item) =>
        !item.IsHuntTrain && item.IsRaid ? DutySettings.ForRaid(item.Event!.GameId).ShowClears : DutySettings.ShowsClears(item.TerritoryId);

    private void DrawClearedItem(EncounterListItem item)
    {
        var label = item.IsCleared ? PanelLabels.MarkAsNotCleared : PanelLabels.MarkAsCleared;
        if (!GlassMenu.Item(label, item.IsCleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
        {
            return;
        }

        if (!SetCleared(item, !item.IsCleared))
        {
            return;
        }

        this.Invalidate();
        if (this.IsSelected(item))
        {
            this.Open(item);
        }
    }

    private static bool SetCleared(EncounterListItem item, bool cleared)
    {
        if (!item.IsRaid)
        {
            return PlayerEncounterService.SetEncounterCleared(item.Id, cleared);
        }

        FieldOpEvents.SetCleared(item.Event!.Id, cleared);
        return true;
    }

    private void DrawDeleteFloorSetItem(EncounterListItem item)
    {
        if (GlassMenu.Item(PanelLabels.DeleteFloorSet, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(DeepDungeonRun.IsOnlyFloorSet(item.Id)), () => this.DeleteFloorSet(item));
        }
    }

    private void DeleteFloorSet(EncounterListItem item)
    {
        var runRemains = DeepDungeonRun.DeleteFloorSet(item.Id, item.Event!.Id);
        if (this.Presenter.SelectedEncounterId == item.Id)
        {
            if (runRemains)
            {
                this.Presenter.OpenEncounter(item.Id);
            }
            else
            {
                this.Presenter.HidePanel();
            }
        }

        this.Invalidate();
    }

    private void DeleteEncounter(EncounterListItem item)
    {
        if (!PlayerEncounterService.DeleteEncounterForEveryone(item.Id))
        {
            return;
        }

        if (this.Presenter.SelectedEncounterId == item.Id)
        {
            this.Presenter.HidePanel();
        }

        this.Invalidate();
    }

    private string TimeLine(long created) =>
        this.Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeSpan() : EncounterFormat.LocalTime(created);

    #endregion

    #region Nested Classes

    private sealed record EncounterListItem(int Id, long Created, uint TerritoryId, DutyCategory Category, string DutyName, LocationType Type, bool IsCleared, bool HasPlayers, string RowKey, EncounterEvent? Event = null, bool IsRanked = false, bool IsHuntTrain = false, FarmParty? Farm = null, bool IsFateFarm = false)
    {
        #region Properties

        public string DisplayName => this.Farm != null ? FarmPartyLabel.Title(this.Farm, this.DutyName) + " " + this.DutyName : PvpModes.WithRanked(this.DutyName, this.IsRanked);

        public bool IsFloorSet => this.Event?.Type == EncounterEventType.DeepDungeonSet;

        public bool IsRaid => this.Event?.Type == EncounterEventType.FieldOpRaid;

        #endregion

        #region Methods

        public bool Holds(int encounterId) => this.Farm?.Contains(encounterId) ?? this.Id == encounterId;

        #endregion
    }

    private readonly record struct ListQuery(EncounterFilter Filter, DutyCategory Category, string Search, SearchType SearchType, EncounterSortOrder SortOrder, string Excluded, bool ShowsFates, int RatingsVersion);

    #endregion
}
