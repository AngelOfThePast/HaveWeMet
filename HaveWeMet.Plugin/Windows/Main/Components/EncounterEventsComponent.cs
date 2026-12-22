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
    private List<ListedEvent> ListedEvents = [];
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
        this.ListedEvents = FieldOpEvents.ForEncounter(encounter_id)
            .Select(e => new ListedEvent(e, FieldOpEvents.Name(e), FieldOpEvents.TypeName(e.Type)))
            .ToList();
    }

    public void Draw()
    {
        this.DeletePrompt.Draw();
        if (this.ListedEvents.Count == 0)
        {
            ImGui.TextDisabled(this.IsRun ? NoFloorSetsText : NoEventsText);
            return;
        }

        var layout = LayOut(this.Columns(), this.ListedEvents);
        DrawHeadings(layout);
        ScrollCanvas.RequireLastItem();

        for (var index = 0; index < this.ListedEvents.Count; index++)
        {
            var shownEvent = this.ListedEvents[index];
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.ClickableRow($"###EncounterEvent_{index}"))
            {
                this.OpenEvent(shownEvent.Event);
            }

            if (!ServiceContext.FieldOpService.IsOpenEvent(shownEvent.Event.Id))
            {
                GlassMenu.OpenOnRightClick(MenuId(index));
            }

            DrawCells(layout, shownEvent, left);
            ScrollCanvas.RequireLastItem();
            if (shownEvent.Event.Wiped)
            {
                MoveTo(left, layout.EndX, false);
                DefaultTagLabel.Default(TagType.Marker, (uint)EncounterMarker.FloorWipe, FloorWipeName);
                ScrollCanvas.RequireLastItem();
            }

            this.DrawEventMenu(index, this.ListedEvents[index].Event);
        }
    }

    private List<RowColumn<ListedEvent>> Columns()
    {
        var columns = new List<RowColumn<ListedEvent>>
        {
            TextColumn<ListedEvent>(TimeHeading, e => EncounterFormat.LocalTime(e.Event.Started)),
            new(this.Heading(this.ListedEvents.Count), e => DefaultTagLabel.EventWidth(e.Event, e.Name), e => DefaultTagLabel.Event(e.Event, e.Name)),
        };
        if (this.IsRun)
        {
            return columns;
        }

        columns.Add(TextColumn<ListedEvent>(TypeHeading, e => e.Type));
        columns.Add(TextColumn<ListedEvent>(PlayersHeading, e => e.Event.PlayerCount.ToString()));
        return columns;
    }

    private static string MenuId(int index)
    {
        return $"###EventMenu_{index}";
    }

    private void DrawEventMenu(int index, EncounterEvent encounter_event)
    {
        using var popup = GlassMenu.Begin(MenuId(index));
        if (!popup.Success)
        {
            return;
        }

        if (this.IsRun && GlassMenu.Item(Language.DeleteFloorSet, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(this.ListedEvents.Count == 1), () => this.DeleteFloorSet(encounter_event));
        }
        else if (!this.IsRun && GlassMenu.Item(Language.DeleteEvent, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(Language.DeleteEventQuestion, () => this.DeleteEvent(encounter_event));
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

    private readonly record struct ListedEvent(EncounterEvent Event, string Name, string Type);

    #endregion
}
