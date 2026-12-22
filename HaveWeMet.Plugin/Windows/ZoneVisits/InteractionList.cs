using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public static class InteractionList
{
    #region Fields

    private static readonly RowColumn<ListedInteraction> TimeColumn = TextColumn<ListedInteraction>("Time", Interaction => Interaction.Time);
    private static readonly RowColumn<ListedInteraction> AreaColumn = new("Area", Interaction => DefaultTagLabel.AreaWidth(Interaction.TerritoryId, Interaction.Area), Interaction => DefaultTagLabel.Area(Interaction.TerritoryId, Interaction.Area), HoldsPills: true);
    private static readonly RowColumn<ListedInteraction> InteractionColumn = new("Interaction", Interaction => InteractionLabel.Width(Interaction.Names), Interaction => InteractionLabel.Pill(Interaction.Names), HoldsPills: true);
    private static readonly RowColumn<ListedInteraction> EmotesColumn = TextColumn<ListedInteraction>("Emotes", Interaction => Interaction.EmoteCount.ToString());
    private static readonly List<RowColumn<ListedInteraction>> Columns = [TimeColumn, InteractionColumn, EmotesColumn];
    private static readonly List<RowColumn<ListedInteraction>> ColumnsWithArea = [TimeColumn, InteractionColumn, AreaColumn, EmotesColumn];

    #endregion

    #region Methods

    public static void Draw(IEnumerable<Interaction> sorted_rows, bool shows_area, Action<int> open_encounter)
    {
        var entries = sorted_rows.GroupBy(r => r.EncounterId)
                                 .Select(ToEntry)
                                 .ToList();
        var layout = LayOut(shows_area ? ColumnsWithArea : Columns, entries);
        DrawHeadings(layout);
        ListedInteraction? clicked = null;
        foreach (var interaction in entries)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.ClickableRow($"###InteractionEntry_{interaction.EncounterId}"))
            {
                clicked = interaction;
            }

            DrawCells(layout, interaction, left);
        }

        if (clicked != null)
        {
            open_encounter(clicked.EncounterId);
        }
    }

    private static ListedInteraction ToEntry(IGrouping<int, Interaction> interactions)
    {
        var firstInteraction = interactions.First();
        return new ListedInteraction(
            interactions.Key,
            EncounterFormat.LocalTimeRange(interactions.Min(r => r.Created), interactions.Max(r => r.Created)),
            firstInteraction.TerritoryId,
            ZoneVisitNames.Name(firstInteraction.TerritoryId, firstInteraction.Ward),
            Interactions.JoinNames(interactions.Select(r => r.PlayerId)
                                               .Distinct()),
            interactions.Count());
    }

    #endregion

    #region Nested Classes

    private sealed record ListedInteraction(int EncounterId, string Time, uint TerritoryId, string Area, string Names, int EmoteCount);

    #endregion
}
