using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public class EncounterEventsComponent
{
    #region Properties

    private Action<EncounterEvent> OpenEvent { get; }
    private Action<bool> OnEventDeleted { get; }
    private ConfirmPrompt DeletePrompt { get; } = new("##EventDeletePrompt");
    private List<ListedEvent> ListedEvents { get; set; } = [];
    private bool IsRun { get; set; }

    #endregion

    #region Constructors

    public EncounterEventsComponent(Action<EncounterEvent> open_event, Action<bool> on_event_deleted)
    {
        this.OpenEvent = open_event;
        this.OnEventDeleted = on_event_deleted;
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        this.DeletePrompt.Draw();
        if (this.ListedEvents.Count == 0)
        {
            ImGui.TextDisabled(this.IsRun ? Language.NoFloorSetsRecorded : Language.NoEventsRecorded);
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
                DefaultTagLabel.Default(TagType.Marker, (uint)EncounterMarker.FloorWipe, Language.FloorWipe);
                ScrollCanvas.RequireLastItem();
            }

            this.DrawEventMenu(index, shownEvent.Event);
        }
    }

    private List<RowColumn<ListedEvent>> Columns()
    {
        var columns = new List<RowColumn<ListedEvent>>
        {
            TextColumn<ListedEvent>(Language.Time, e => EncounterFormat.LocalTime(e.Event.Started)),
            new(string.Format(this.IsRun ? Language.FloorSetsCount : Language.EventsCount, this.ListedEvents.Count), e => DefaultTagLabel.EventWidth(e.Event, e.Name), e => DefaultTagLabel.Event(e.Event, e.Name)),
        };
        if (!this.IsRun)
        {
            columns.Add(TextColumn<ListedEvent>(Language.Type, e => e.Type));
            columns.Add(TextColumn<ListedEvent>(Language.Players, e => e.Event.PlayerCount.ToString()));
        }

        return columns;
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

    private static string MenuId(int index)
    {
        return $"###EventMenu_{index}";
    }

    #endregion

    #region Actions

    private void DeleteFloorSet(EncounterEvent floor_set)
    {
        var hasFloorSetsLeft = DeepDungeonRun.DeleteFloorSet(floor_set.EncounterId, floor_set.Id);
        this.OnEventDeleted(hasFloorSetsLeft);
    }

    private void DeleteEvent(EncounterEvent encounter_event)
    {
        FieldOpEvents.Delete(encounter_event.Id);
        this.OnEventDeleted(true);
    }

    #endregion

    #region Loading

    public void Load(int encounter_id, bool is_run)
    {
        this.IsRun = is_run;
        this.ListedEvents = FieldOpEvents.ForEncounter(encounter_id)
                                         .Select(e => new ListedEvent(e, FieldOpEvents.Name(e), FieldOpEvents.TypeName(e.Type)))
                                         .ToList();
    }

    #endregion

    #region Nested Classes

    private readonly record struct ListedEvent(EncounterEvent Event, string Name, string Type);

    #endregion
}
