using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterEventsComponent
{
    #region Fields

    private const string FloorWipeName = "Floor wipe";
    private const string TypeHeading = "Type";
    private const string TimeHeading = "Time";
    private const string PlayersHeading = "Players";
    private const string NoEventsText = "No events were recorded on this visit.";
    private const string NoFloorSetsText = "No floor sets were recorded on this run.";
    private readonly Action<EncounterEvent> OpenEvent;
    private readonly Action<bool> OnEventDeleted;
    private readonly ConfirmPrompt DeletePrompt = new("##EventDeletePrompt");
    private List<EventRow> Rows = [];
    private bool IsRun;

    #endregion

    #region Constructors

    public EncounterEventsComponent(Action<EncounterEvent> openEvent, Action<bool> onEventDeleted)
    {
        OpenEvent = openEvent;
        OnEventDeleted = onEventDeleted;
    }

    #endregion

    #region Methods

    private string Heading(int count) => IsRun ? $"Floor Sets ({count})" : $"Events ({count})";

    public void Load(int encounterId, bool isRun)
    {
        IsRun = isRun;
        Rows = FieldOpEvents.ForEncounter(encounterId)
            .Select(encounterEvent => new EventRow(encounterEvent, FieldOpEvents.Name(encounterEvent), FieldOpEvents.TypeName(encounterEvent.Type)))
            .ToList();
    }

    public void Draw()
    {
        DeletePrompt.Draw();
        if (Rows.Count == 0)
        {
            ImGui.TextDisabled(IsRun ? NoFloorSetsText : NoEventsText);
            return;
        }

        var layout = LayOut(Columns(), Rows);
        DrawHeadings(layout);
        ScrollCanvas.RequireLastItem();

        for (var index = 0; index < Rows.Count; index++)
        {
            DrawEventRow(index, Rows[index], layout);
            DrawEventMenu(index, Rows[index].Event);
        }
    }

    private List<RowColumn<EventRow>> Columns()
    {
        var columns = new List<RowColumn<EventRow>>
        {
            TextColumn<EventRow>(TimeHeading, row => EncounterFormat.LocalTime(row.Event.Started)),
            new(Heading(Rows.Count), row => DefaultTagLabel.EventWidth(row.Event, row.Name), row => DefaultTagLabel.Event(row.Event, row.Name)),
        };
        if (IsRun)
        {
            return columns;
        }

        columns.Add(TextColumn<EventRow>(TypeHeading, row => row.Type));
        columns.Add(TextColumn<EventRow>(PlayersHeading, row => row.Event.PlayerCount.ToString()));
        return columns;
    }

    private void DrawEventRow(int index, EventRow row, RowLayout<EventRow> layout)
    {
        var left = ImGui.GetCursorPosX();
        if (DefaultTagLabel.Row($"###EncounterEvent_{index}"))
        {
            OpenEvent(row.Event);
        }

        if (!IsInProgress(row.Event))
        {
            GlassMenu.OpenOnRightClick(MenuId(index));
        }

        DrawCells(layout, row, left);
        ScrollCanvas.RequireLastItem();
        if (!row.Event.Wiped)
        {
            return;
        }

        MoveTo(left, layout.EndX, false);
        DefaultTagLabel.Default(TagType.Marker, (uint)EncounterMarker.FloorWipe, FloorWipeName);
        ScrollCanvas.RequireLastItem();
    }

    private static string MenuId(int index) => $"###EventMenu_{index}";

    private static bool IsInProgress(EncounterEvent encounterEvent) =>
        ServiceContext.FieldOpService.IsOpenEvent(encounterEvent.Id);

    private void DrawEventMenu(int index, EncounterEvent encounterEvent)
    {
        using var popup = GlassMenu.Begin(MenuId(index));
        if (!popup.Success)
        {
            return;
        }

        if (IsRun && GlassMenu.Item(PanelLabels.DeleteFloorSet, FontAwesomeIcon.Trash))
        {
            DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(Rows.Count == 1), () => DeleteFloorSet(encounterEvent));
        }
        else if (!IsRun && GlassMenu.Item(PanelLabels.DeleteEvent, FontAwesomeIcon.Trash))
        {
            DeletePrompt.AskToDelete(PanelLabels.DeleteEventQuestion, () => DeleteEvent(encounterEvent));
        }
    }

    private void DeleteFloorSet(EncounterEvent floorSet) =>
        OnEventDeleted(DeepDungeonRun.DeleteFloorSet(floorSet.EncounterId, floorSet.Id));

    private void DeleteEvent(EncounterEvent encounterEvent)
    {
        FieldOpEvents.Delete(encounterEvent.Id);
        OnEventDeleted(true);
    }

    #endregion

    #region Nested Classes

    private readonly record struct EventRow(EncounterEvent Event, string Name, string Type);

    #endregion
}
