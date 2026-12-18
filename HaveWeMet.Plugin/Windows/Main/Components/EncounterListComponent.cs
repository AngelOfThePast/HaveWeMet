using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Extensions;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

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

    private bool IsRaidOpen => Presenter.SelectedEventId != 0 && AllItems.Any(item => item.IsRaid && item.Event!.Id == Presenter.SelectedEventId);

    private bool ShowsTimeLine => Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => ShowsTimeLine ?ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    private float ItemHeight => DateLineHeight + DefaultTagLabel.RowHeight;

    #endregion

    #region Constructors

    public EncounterListComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    #endregion

    #region Methods

    public void Invalidate() => LoadedAt = 0;

    public override void Draw()
    {
        DeletePrompt.Draw();
        ReloadWhenStale();
        RefreshVisibleItems();
        ShowSelectedEncounter();
        DrawFilterCombo();
        DrawDutyTypeCombo();
        DrawSearchBox();
        RefreshVisibleItems();
        Pager.DrawList(VisibleItems.Count, Config.EncounterListPageSize, DrawRows, Config.EncounterSortOrder == EncounterSortOrder.Alphabetical ? LettersOnPage : null);
    }

    private void ReloadWhenStale()
    {
        var isFresh = LoadedAt != 0 && Environment.TickCount64 - LoadedAt < ReloadIntervalMs;
        if (!isFresh)
        {
            Reload();
        }
    }

    private void Reload()
    {
        LoadedAt = Environment.TickCount64;
        AllItems = WithFarms(WithEvents(PlayerEncounterService.GetEncounterListRows()
            .Select(ToItem)
            .OfType<EncounterListItem>()
            .Where(item => !IsOverworldItem(item))
            .ToList()));
        AppliedQuery = null;
        ResetUnknownFilter();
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
        if (Enum.IsDefined(Config.EncounterFilter))
        {
            return;
        }

        Config.EncounterFilter = EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void RefreshVisibleItems()
    {
        var query = CurrentQuery();
        if (query == AppliedQuery)
        {
            return;
        }

        AppliedQuery = query;
        FilterCategories = DutyCategories.OtherLast(ListedItems().Where(item => item.HasPlayers).Select(item => item.Category).Distinct(), category => category).ToList();
        var category = SelectedCategory();
        var matches = CandidateItems(query.Filter).Where(item => MatchesFilter(item, query.Filter, category) && MatchesSearch(item, query.Search, query.SearchType));
        VisibleItems = Sort(matches, query.SortOrder).ToList();
        GoToFirstPageWhenChanged(query);
    }

    private void GoToFirstPageWhenChanged(ListQuery query)
    {
        var pagedQuery = query with { RatingsVersion = 0 };
        if (pagedQuery == PagedQuery)
        {
            return;
        }

        PagedQuery = pagedQuery;
        Pager.GoToFirstPage();
    }

    private IEnumerable<EncounterListItem> CandidateItems(EncounterFilter filter)
    {
        if (filter == EncounterFilter.ByDutyType)
        {
            return ListedItems();
        }

        var excluded = Config.ExcludedDutyCategories.ToHashSet();
        return ListedItems().Where(item => !excluded.Contains(item.Category));
    }

    private IEnumerable<EncounterListItem> ListedItems() =>
        AllItems.Where(item => !item.IsHuntTrain && (!item.IsFateFarm || Config.ShowFatesInEncounters));

    private ListQuery CurrentQuery() => new(
        ActiveFilter(),
        Config.EncounterDutyCategoryFilter,
        ActiveSearch(),
        Config.EncounterSearchType,
        Config.EncounterSortOrder,
        string.Join(',', Config.ExcludedDutyCategories),
        Config.ShowFatesInEncounters,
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
        Config.ShowEncounterFilter ? Config.EncounterFilter : EncounterFilter.AllEncounters;

    private string ActiveSearch() =>
        Config.ShowEncounterSearchBox ? SearchText.Trim() : string.Empty;

    private static bool MatchesFilter(EncounterListItem item, EncounterFilter filter, DutyCategory category) =>
        item.HasPlayers == (filter != EncounterFilter.SoloEncounters) && MatchesChosenFilter(item, filter, category);

    private static bool MatchesChosenFilter(EncounterListItem item, EncounterFilter filter, DutyCategory category) => filter switch
    {
        EncounterFilter.ClearedEncounters => IsShownCleared(item),
        EncounterFilter.ByDutyType => item.Category == category,
        _ => true,
    };

    private DutyCategory SelectedCategory() =>
        FilterCategories.Contains(Config.EncounterDutyCategoryFilter) ? Config.EncounterDutyCategoryFilter : FilterCategories.FirstOrDefault();

    private static bool MatchesSearch(EncounterListItem item, string search, SearchType searchType) =>
        search.Length == 0 || PlayerSearchService.Match(item.DisplayName, search, searchType);

    private void ShowSelectedEncounter()
    {
        var selectedId = Presenter.SelectedEncounterId;
        if (selectedId == LastShownEncounterId)
        {
            return;
        }

        LastShownEncounterId = selectedId;
        if (selectedId == 0)
        {
            return;
        }

        Reload();
        RefreshVisibleItems();
        ListEncounter(selectedId);
        GoToSelectedPage();
    }

    private void GoToSelectedPage()
    {
        if (VisibleItems.Where((item, index) => IsSelected(item) && Pager.IsOnPage(index, Config.EncounterListPageSize)).Any())
        {
            return;
        }

        var selectedIndex = VisibleItems.FindIndex(IsSelected);
        if (selectedIndex >= 0)
        {
            Pager.GoToItem(selectedIndex, Config.EncounterListPageSize);
        }
    }

    private void ListEncounter(int selectedId)
    {
        if (IsVisible(selectedId) || !IsKnown(selectedId))
        {
            return;
        }

        SearchText = string.Empty;
        RefreshVisibleItems();
        if (IsVisible(selectedId))
        {
            return;
        }

        Config.EncounterFilter = IsSolo(selectedId) ? EncounterFilter.SoloEncounters : EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(Config);
        RefreshVisibleItems();
    }

    private bool IsSolo(int encounterId) => AllItems.Any(item => item.Holds(encounterId) && !item.HasPlayers);

    private bool IsVisible(int encounterId) => VisibleItems.Any(item => item.Holds(encounterId));

    private bool IsKnown(int encounterId) => AllItems.Any(item => item.Holds(encounterId));

    private void DrawFilterCombo()
    {
        if (!Config.ShowEncounterFilter)
        {
            return;
        }

        var filter = Config.EncounterFilter;
        if (!DrawFilterChoices(ref filter))
        {
            return;
        }

        Config.EncounterFilter = filter;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private bool DrawFilterChoices(ref EncounterFilter filter)
    {
        var labels = FilterOrder.Select(choice => Utils.GetLoc(choice.ToString())).ToArray();
        var selected = Math.Max(Array.IndexOf(FilterOrder, filter), 0);
        if (Config.ShowEncounterCountInFilter)
        {
            labels[selected] = $"{labels[selected]} ({VisibleItems.Count.ToString("N0", CultureInfo.CurrentCulture)})";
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
        if (!Config.ShowEncounterSearchBox)
        {
            return;
        }

        ImGui.SetNextItemWidth(-1);
        Helper.GlassSearch("###EncounterList_Search", PanelLabels.SearchEncounters, ref SearchText, MaxSearchLength);
    }

    private void DrawDutyTypeCombo()
    {
        if (ActiveFilter() != EncounterFilter.ByDutyType || FilterCategories.Count == 0)
        {
            return;
        }

        var options = FilterCategories.Select(category => new Helper.IconOption((int)category, DutyCategories.Name(category), DutyCategories.Icon(category))).ToList();
        var selectedId = (int)SelectedCategory();
        if (!Helper.IconCombo("###EncounterList_DutyType", options, ref selectedId))
        {
            return;
        }

        Config.EncounterDutyCategoryFilter = (DutyCategory)selectedId;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private string? LettersOnPage(int pageStart, int pageEnd) =>
        LetterRange.Of(VisibleItems.Take(pageStart..pageEnd).Select(item => item.DutyName).ToList());

    private void DrawRows(int pageStart, int rowCount)
    {
        if (VisibleItems.Count == 0)
        {
            ImGui.TextUnformatted(PanelLabels.NoEncounters);
            return;
        }

        using var clipper = new ListClipper(rowCount);
        while (clipper.Step())
        {
            Pager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = pageStart + clipper.DisplayStart; index < pageStart + clipper.DisplayEnd && index < VisibleItems.Count; index++)
            {
                DrawItem(VisibleItems[index]);
                DrawItemMenu(VisibleItems[index]);
            }
        }
    }

    private void DrawItem(EncounterListItem item)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(item.TerritoryId), IsShownCleared(item));

        var isSelected = IsSelected(item);
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###EncounterListRow_{item.RowKey}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), ItemHeight)))
        {
            ToggleOpen(item);
        }

        GlassMenu.OpenOnRightClick(MenuId(item));

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), TimeLine(item.Created));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, DateLineHeight));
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
        ? Presenter.SelectedEventId == item.Event!.Id
        : item.Holds(Presenter.SelectedEncounterId) && !IsRaidOpen;

    private void ToggleOpen(EncounterListItem item)
    {
        var isOpen = IsSelected(item) && (item.Farm == null || Presenter.IsFarmOpen);
        if (isOpen && Config.PanelType == PanelType.Encounter)
        {
            Presenter.CloseEncounter();
            return;
        }

        Open(item);
    }

    private void Open(EncounterListItem item)
    {
        if (item.IsRaid)
        {
            Presenter.OpenEvent(item.Event!);
        }
        else if (item.Farm is { } farm)
        {
            Presenter.OpenFarm(farm);
        }
        else
        {
            Presenter.OpenEncounter(item.Id);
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
            Open(item);
        }

        if (item.Farm != null)
        {
            return;
        }

        var isInProgress = ServiceContext.EncounterService.CurrentEncounter?.Id == item.Id;
        using var disabled = ImRaii.Disabled(isInProgress);
        if (!item.IsFloorSet && ShowsClears(item))
        {
            DrawClearedItem(item);
        }

        if (item.IsFloorSet)
        {
            DrawDeleteFloorSetItem(item);
        }
        else if (!item.IsRaid && GlassMenu.Item(PanelLabels.DeleteEncounter, FontAwesomeIcon.Trash))
        {
            DeletePrompt.AskToDeleteOrBatch(DeleteEncounterQuestion, ConfirmPrompt.EncountersName, () => DeleteEncounter(item), () => Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));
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

        Invalidate();
        if (IsSelected(item))
        {
            Open(item);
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
            DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(DeepDungeonRun.IsOnlyFloorSet(item.Id)), () => DeleteFloorSet(item));
        }
    }

    private void DeleteFloorSet(EncounterListItem item)
    {
        var runRemains = DeepDungeonRun.DeleteFloorSet(item.Id, item.Event!.Id);
        if (Presenter.SelectedEncounterId == item.Id)
        {
            if (runRemains)
            {
                Presenter.OpenEncounter(item.Id);
            }
            else
            {
                Presenter.HidePanel();
            }
        }

        Invalidate();
    }

    private void DeleteEncounter(EncounterListItem item)
    {
        if (!PlayerEncounterService.DeleteEncounterForEveryone(item.Id))
        {
            return;
        }

        if (Presenter.SelectedEncounterId == item.Id)
        {
            Presenter.HidePanel();
        }

        Invalidate();
    }

    private string TimeLine(long created) =>
        Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeSpan() : EncounterFormat.LocalTime(created);

    #endregion

    #region Nested Classes

    private sealed record EncounterListItem(int Id, long Created, uint TerritoryId, DutyCategory Category, string DutyName, LocationType Type, bool IsCleared, bool HasPlayers, string RowKey, EncounterEvent? Event = null, bool IsRanked = false, bool IsHuntTrain = false, FarmParty? Farm = null, bool IsFateFarm = false)
    {
        #region Properties

        public string DisplayName => Farm != null ? FarmPartyLabel.Title(Farm, DutyName) + " " + DutyName : PvpModes.WithRanked(DutyName, IsRanked);

        public bool IsFloorSet => Event?.Type == EncounterEventType.DeepDungeonSet;

        public bool IsRaid => Event?.Type == EncounterEventType.FieldOpRaid;

        #endregion

        #region Methods

        public bool Holds(int encounterId) => Farm?.Contains(encounterId) ?? Id == encounterId;

        #endregion
    }

    private readonly record struct ListQuery(EncounterFilter Filter, DutyCategory Category, string Search, SearchType SearchType, EncounterSortOrder SortOrder, string Excluded, bool ShowsFates, int RatingsVersion);

    #endregion
}
