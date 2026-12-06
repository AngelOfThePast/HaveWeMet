using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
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
    private sealed record EncounterListItem(int Id, string DateText, uint TerritoryId, string DutyName, LocationType Type, bool IsCleared);

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;

    private readonly IMainPresenter Presenter;
    private List<EncounterListItem> AllItems = [];
    private List<EncounterListItem> VisibleItems = [];
    private long LoadedAt;
    private string SearchText = string.Empty;
    private string? AppliedSearch;
    private EncounterFilter? AppliedFilter;
    private int LastShownEncounterId;

    public EncounterListComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    public void Invalidate() => LoadedAt = 0;

    public override void Draw()
    {
        ReloadWhenStale();
        RefreshVisibleItems();
        ShowSelectedEncounter();
        DrawFilterCombo();
        DrawSearchBox();
        RefreshVisibleItems();
        DrawItems();
    }

    private void ReloadWhenStale()
    {
        var isFresh = LoadedAt != 0 && Environment.TickCount64 - LoadedAt < ReloadIntervalMs;
        if (!isFresh)
            Reload();
    }

    private void Reload()
    {
        LoadedAt = Environment.TickCount64;
        AllItems = PlayerEncounterService.GetEncounterListRows()
            .Select(ToItem)
            .OfType<EncounterListItem>()
            .ToList();
        AppliedFilter = null;
    }

    private static EncounterListItem? ToItem(EncounterListRow row)
    {
        if (!Sheets.Locations.TryGetValue((uint)row.territory_type_id, out var location) || !IsDuty(location.LocationType))
            return null;

        var dutyName = location.GetName();
        return new EncounterListItem(
            row.id,
            EncounterFormat.LocalTime(row.created),
            (uint)row.territory_type_id,
            string.IsNullOrEmpty(dutyName) ? PanelLabels.UnknownDuty : dutyName,
            location.LocationType,
            row.cleared != 0);
    }

    private static bool IsDuty(LocationType type) => type is LocationType.Content or LocationType.HighEndContent;

    private void RefreshVisibleItems()
    {
        var filter = Config.EncounterFilter;
        if (filter == AppliedFilter && SearchText == AppliedSearch)
            return;

        AppliedFilter = filter;
        AppliedSearch = SearchText;
        var search = SearchText.Trim();
        VisibleItems = AllItems
            .Where(item => MatchesFilter(item, filter) && MatchesSearch(item, search))
            .ToList();
    }

    private static bool MatchesFilter(EncounterListItem item, EncounterFilter filter) => filter switch
    {
        EncounterFilter.ClearedEncounters => item.IsCleared,
        EncounterFilter.UnclearedEncounters => !item.IsCleared,
        EncounterFilter.HighEndEncounters => item.Type == LocationType.HighEndContent,
        EncounterFilter.NormalEncounters => item.Type == LocationType.Content,
        _ => true,
    };

    private static bool MatchesSearch(EncounterListItem item, string search) =>
        search.Length == 0 || item.DutyName.Contains(search, StringComparison.OrdinalIgnoreCase);

    private void ShowSelectedEncounter()
    {
        var selectedId = Presenter.SelectedEncounterId;
        if (selectedId == LastShownEncounterId)
            return;

        LastShownEncounterId = selectedId;
        if (selectedId == 0)
            return;

        Reload();
        RefreshVisibleItems();
        if (IsVisible(selectedId) || !IsKnown(selectedId))
            return;

        SearchText = string.Empty;
        RefreshVisibleItems();
        if (IsVisible(selectedId))
            return;

        Config.EncounterFilter = EncounterFilter.AllEncounters;
        ServiceContext.ConfigService.SaveConfig(Config);
        RefreshVisibleItems();
    }

    private bool IsVisible(int encounterId) => VisibleItems.Any(item => item.Id == encounterId);

    private bool IsKnown(int encounterId) => AllItems.Any(item => item.Id == encounterId);

    private void DrawFilterCombo()
    {
        var filter = Config.EncounterFilter;
        var countText = $"({VisibleItems.Count.ToString("N0", CultureInfo.CurrentCulture)})";
        if (!Helper.Combo("###EncounterList_Filter", ref filter, countText))
            return;

        Config.EncounterFilter = filter;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawSearchBox()
    {
        ImGui.SetNextItemWidth(-1);
        Helper.GlassSearch("###EncounterList_Search", PanelLabels.SearchEncounters, ref SearchText, MaxSearchLength);
    }

    private void DrawItems()
    {
        using var listChild = ImRaii.Child("###EncounterList", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (!listChild.Success)
            return;

        if (VisibleItems.Count == 0)
        {
            ImGui.TextUnformatted(PanelLabels.NoEncounters);
            return;
        }

        using var clipper = new ListClipper(VisibleItems.Count);
        while (clipper.Step())
        {
            for (var index = clipper.DisplayStart; index < clipper.DisplayEnd && index < VisibleItems.Count; index++)
                DrawItem(VisibleItems[index]);
        }
    }

    private void DrawItem(EncounterListItem item)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, PanelText.ClearedColor, item.IsCleared);

        var isSelected = Presenter.SelectedEncounterId == item.Id;
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###EncounterListRow_{item.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), ItemHeight)))
            Presenter.OpenEncounter(item.Id);

        var nextRowStart = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), item.DateText);
        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, DateLineHeight));
        DefaultTagLabel.Duty(item.TerritoryId, item.DutyName);
        ImGui.SetCursorScreenPos(nextRowStart);
    }

    private static float DateLineHeight => ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;

    private static float ItemHeight => DateLineHeight + DefaultTagLabel.RowHeight;
}
