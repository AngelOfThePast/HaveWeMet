using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterEventsComponent
{
    private readonly record struct EventRow(EncounterEvent Event, string Name, string Type);

    private const float NameOffset = 140f;
    private const float TypeOffset = 400f;
    private const float PlayersOffset = 560f;
    private const float OutcomeOffset = 650f;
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

    public EncounterEventsComponent(Action<EncounterEvent> openEvent, Action<bool> onEventDeleted)
    {
        OpenEvent = openEvent;
        OnEventDeleted = onEventDeleted;
    }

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

        PanelText.Heading(TimeHeading);
        ImGuiHelpers.ScaledRelativeSameLine(NameOffset);
        PanelText.Heading(Heading(Rows.Count));
        if (!IsRun)
            DrawDetailHeadings();

        for (var index = 0; index < Rows.Count; index++)
        {
            DrawEventRow(index, Rows[index]);
            DrawEventMenu(index, Rows[index].Event);
        }
    }

    private static void DrawDetailHeadings()
    {
        ImGuiHelpers.ScaledRelativeSameLine(TypeOffset);
        PanelText.Heading(TypeHeading);
        ImGuiHelpers.ScaledRelativeSameLine(PlayersOffset);
        PanelText.Heading(PlayersHeading);
    }

    private static void DrawDetails(EventRow row)
    {
        ImGuiHelpers.ScaledRelativeSameLine(TypeOffset);
        DefaultTagLabel.Text(row.Type);
        ImGuiHelpers.ScaledRelativeSameLine(PlayersOffset);
        DefaultTagLabel.Text(row.Event.PlayerCount.ToString());
    }

    private void DrawEventRow(int index, EventRow row)
    {
        if (DefaultTagLabel.Row($"###EncounterEvent_{index}"))
            OpenEvent(row.Event);
        if (!IsInProgress(row.Event))
            GlassMenu.OpenOnRightClick(MenuId(index));

        DefaultTagLabel.Text(EncounterFormat.LocalTime(row.Event.Started));
        ImGuiHelpers.ScaledRelativeSameLine(NameOffset);
        DefaultTagLabel.Event(row.Event, row.Name);
        if (!IsRun)
            DrawDetails(row);

        if (!row.Event.Wiped)
            return;

        ImGuiHelpers.ScaledRelativeSameLine(IsRun ? TypeOffset : OutcomeOffset);
        DefaultTagLabel.Default(TagType.Marker, (uint)EncounterMarker.FloorWipe, FloorWipeName);
    }

    private static string MenuId(int index) => $"###EventMenu_{index}";

    private static bool IsInProgress(EncounterEvent encounterEvent) =>
        ServiceContext.FieldOpService.IsOpenEvent(encounterEvent.Id);

    private void DrawEventMenu(int index, EncounterEvent encounterEvent)
    {
        using var popup = GlassMenu.Begin(MenuId(index));
        if (!popup.Success)
            return;

        if (IsRun && GlassMenu.Item(PanelLabels.DeleteFloorSet, FontAwesomeIcon.Trash))
            DeletePrompt.AskToDelete(PanelLabels.DeleteFloorSetQuestion(Rows.Count == 1), () => DeleteFloorSet(encounterEvent));
        else if (!IsRun && GlassMenu.Item(PanelLabels.DeleteEvent, FontAwesomeIcon.Trash))
            DeletePrompt.AskToDelete(PanelLabels.DeleteEventQuestion, () => DeleteEvent(encounterEvent));
    }

    private void DeleteFloorSet(EncounterEvent floorSet) =>
        OnEventDeleted(DeepDungeonRun.DeleteFloorSet(floorSet.EncounterId, floorSet.Id));

    private void DeleteEvent(EncounterEvent encounterEvent)
    {
        FieldOpEvents.Delete(encounterEvent.Id);
        OnEventDeleted(true);
    }
}
