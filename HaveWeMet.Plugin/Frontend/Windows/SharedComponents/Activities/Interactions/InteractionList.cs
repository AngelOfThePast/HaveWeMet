using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public static class InteractionList
{
    #region Properties

    private static RowColumn<ListedInteraction> TimeColumn => TextColumn<ListedInteraction>(Language.Time, i => i.Time);

    private static RowColumn<ListedInteraction> InteractionColumn => new(Language.Interaction, i => InteractionLabel.Width(i.Names), i => InteractionLabel.Pill(i.Names), HoldsPills: true);

    private static RowColumn<ListedInteraction> AreaColumn => new(Language.Area, i => DefaultTagLabel.AreaWidth(i.TerritoryId, i.Area), i => DefaultTagLabel.Area(i.TerritoryId, i.Area), HoldsPills: true);

    private static RowColumn<ListedInteraction> EmotesColumn => TextColumn<ListedInteraction>(Language.Emotes, i => i.EmoteCount.ToString());

    #endregion

    #region Drawing

    public static void Draw(IEnumerable<Interaction> sorted_interactions, bool shows_area, Action<int> open_encounter)
    {
        var entries = sorted_interactions.GroupBy(i => i.EncounterId)
                                         .Select(ToEntry)
                                         .ToList();
        List<RowColumn<ListedInteraction>> columns = shows_area ? [TimeColumn, InteractionColumn, AreaColumn, EmotesColumn] : [TimeColumn, InteractionColumn, EmotesColumn];
        var layout = LayOut(columns, entries);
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

    #endregion

    #region Loading

    private static ListedInteraction ToEntry(IGrouping<int, Interaction> interactions)
    {
        var firstInteraction = interactions.First();
        return new ListedInteraction(
            interactions.Key,
            EncounterFormat.LocalTimeRange(interactions.Min(i => i.Created), interactions.Max(i => i.Created)),
            firstInteraction.TerritoryId,
            ZoneVisitNames.Name(firstInteraction.TerritoryId, firstInteraction.Ward),
            Interactions.JoinNames(interactions.Select(i => i.PlayerId)
                                               .Distinct()),
            interactions.Count());
    }

    #endregion

    #region Nested Classes

    private sealed record ListedInteraction(int EncounterId, string Time, uint TerritoryId, string Area, string Names, int EmoteCount);

    #endregion
}
