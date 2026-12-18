using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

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

    public EncounterEventsComponent(Action<EncounterEvent> open_event, Action<bool> on_event_deleted)
    {
        this.OpenEvent = open_event;
        this.OnEventDeleted = on_event_deleted;
    }

    #endregion

    #region Methods

    private string Heading(int count)
    {
        return this.IsRun ? $"Floor Sets ({count})" : $"Events ({count})";
    }

    public void Load(int encounter_id, bool is_run)
    {
        this.IsRun = is_run;
        this.Rows = FieldOpEvents.ForEncounter(encounter_id)
            .Select(encounterEvent => new EventRow(encounterEvent, FieldOpEvents.Name(encounterEvent), FieldOpEvents.TypeName(encounterEvent.Type)))
            .ToList();
    }

    public void Draw()
    {
        this.DeletePrompt.Draw();
        if (this.Rows.Count == 0)
        {
            ImGui.TextDisabled(this.IsRun ? NoFloorSetsText : NoEventsText);
            return;
        }

        var layout = LayOut(this.Columns(), this.Rows);
        DrawHeadings(layout);
        ScrollCanvas.RequireLastItem();

        for (var index = 0; index < this.Rows.Count; index++)
        {
            this.DrawEventRow(index, this.Rows[index], layout);
            this.DrawEventMenu(index, this.Rows[index].Event);
        }
    }

    private List<RowColumn<EventRow>> Columns()
    {
        var columns = new List<RowColumn<EventRow>>
        {
            TextColumn<EventRow>(TimeHeading, row => EncounterFormat.LocalTime(row.Event.Started)),
            new(this.Heading(this.Rows.Count), row => DefaultTagLabel.EventWidth(row.Event, row.Name), row => DefaultTagLabel.Event(row.Event, row.Name)),
        };
        if (this.IsRun)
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
            this.OpenEvent(row.Event);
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

    private static string MenuId(int index)
    {
        return $"###EventMenu_{index}";
    }

    private static bool IsInProgress(EncounterEvent encounter_event)
    {
        return ServiceContext.FieldOpService.IsOpenEvent(encounter_event.Id);
    }

    private void DrawEventMenu(int index, EncounterEvent encounter_event)
    {
        using var popup = GlassMenu.Begin(MenuId(index));
        if (!popup.Success)
        {
            return;
        }

        if (this.IsRun && GlassMenu.Item(PanelLabels.DeleteFloorSet, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(this.Rows.Count == 1), () => this.DeleteFloorSet(encounter_event));
        }
        else if (!this.IsRun && GlassMenu.Item(PanelLabels.DeleteEvent, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(PanelLabels.DeleteEventQuestion, () => this.DeleteEvent(encounter_event));
        }
    }

    private void DeleteFloorSet(EncounterEvent floor_set)
    {
        this.OnEventDeleted(DeepDungeonRun.DeleteFloorSet(floor_set.EncounterId, floor_set.Id));
    }

    private void DeleteEvent(EncounterEvent encounter_event)
    {
        FieldOpEvents.Delete(encounter_event.Id);
        this.OnEventDeleted(true);
    }

    #endregion

    #region Nested Classes

    private readonly record struct EventRow(EncounterEvent Event, string Name, string Type);

    #endregion
}
