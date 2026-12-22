using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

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

    public static void Draw(IEnumerable<Interaction> sorted_rows, bool shows_area, Action<int> open_encounter)
    {
        var entries = sorted_rows.GroupBy(r => r.EncounterId)
                                 .Select(ToEntry)
                                 .ToList();
        var layout = LayOut(shows_area ? ColumnsWithArea : Columns, entries);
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
            open_encounter(clicked.EncounterId);
        }
    }

    private static Entry ToEntry(IGrouping<int, Interaction> interactions)
    {
        var first = interactions.First();
        return new Entry(
            interactions.Key,
            EncounterFormat.LocalTimeRange(interactions.Min(r => r.Created), interactions.Max(r => r.Created)),
            first.TerritoryId,
            ZoneVisitNames.Name(first.TerritoryId, first.Ward),
            Interactions.JoinNames(interactions.Select(r => r.PlayerId)
                                               .Distinct()),
            interactions.Count());
    }

    #endregion

    #region Nested Classes

    private sealed record Entry(int EncounterId, string Time, uint TerritoryId, string Area, string Names, int EmoteCount);

    #endregion
}
