using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Helpers;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Components;

public static class InteractionList
{
    #region Fields

    private static readonly RowColumn<Entry> TimeColumn = TextColumn<Entry>("Time", entry => entry.Time);
    private static readonly RowColumn<Entry> AreaColumn = new("Area", entry => DefaultTagLabel.AreaWidth(entry.TerritoryId, entry.Area), entry => DefaultTagLabel.Area(entry.TerritoryId, entry.Area), HoldsPills: true);
    private static readonly RowColumn<Entry> InteractionColumn = new("Interaction", entry => InteractionLabel.Width(entry.Names), entry => InteractionLabel.Pill(entry.Names), HoldsPills: true);
    private static readonly RowColumn<Entry> EmotesColumn = TextColumn<Entry>("Emotes", entry => entry.EmoteCount.ToString());
    private static readonly List<RowColumn<Entry>> Columns = [TimeColumn, InteractionColumn, EmotesColumn];
    private static readonly List<RowColumn<Entry>> ColumnsWithArea = [TimeColumn, InteractionColumn, AreaColumn, EmotesColumn];

    #endregion

    #region Methods

    public static void Draw(IEnumerable<Interaction> sortedRows, bool showsArea, Action<int> openEncounter)
    {
        var entries = sortedRows.GroupBy(row => row.EncounterId).Select(ToEntry).ToList();
        var layout = LayOut(showsArea ? ColumnsWithArea : Columns, entries);
        DrawHeadings(layout);
        Entry? clicked = null;
        foreach (var entry in entries)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###InteractionEntry_{entry.EncounterId}"))
            {
                clicked = entry;
            }

            DrawCells(layout, entry, left);
        }

        if (clicked != null)
        {
            openEncounter(clicked.EncounterId);
        }
    }

    private static Entry ToEntry(IGrouping<int, Interaction> rows)
    {
        var first = rows.First();
        return new Entry(
            rows.Key,
            EncounterFormat.LocalTimeRange(rows.Min(row => row.Created), rows.Max(row => row.Created)),
            first.TerritoryId,
            ZoneVisitNames.Name(first.TerritoryId, first.Ward),
            Interactions.JoinNames(rows.Select(row => row.PlayerId).Distinct()),
            rows.Count());
    }

    #endregion

    #region Nested Classes

    private sealed record Entry(int EncounterId, string Time, uint TerritoryId, string Area, string Names, int EmoteCount);

    #endregion
}
