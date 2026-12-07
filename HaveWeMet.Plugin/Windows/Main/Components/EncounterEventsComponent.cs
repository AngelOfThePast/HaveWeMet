using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterEventsComponent
{
    private readonly record struct EventRow(EncounterEvent Event, string Name, string Type);

    private const float TypeOffset = 260f;
    private const float TimeOffset = 420f;
    private const float PlayersOffset = 560f;
    private const string TypeHeading = "Type";
    private const string TimeHeading = "Time";
    private const string PlayersHeading = "Players";
    private const string NoEventsText = "No events were recorded on this visit.";

    private readonly Action<EncounterEvent> OpenEvent;
    private List<EventRow> Rows = [];

    public EncounterEventsComponent(Action<EncounterEvent> openEvent)
    {
        OpenEvent = openEvent;
    }

    private static string Heading(int count) => $"Events ({count})";

    public void Load(int encounterId)
    {
        Rows = FieldOpEvents.ForEncounter(encounterId)
            .Select(encounterEvent => new EventRow(encounterEvent, FieldOpEvents.Name(encounterEvent), FieldOpEvents.TypeName(encounterEvent.Type)))
            .ToList();
    }

    public void Draw()
    {
        if (Rows.Count == 0)
        {
            ImGui.TextDisabled(NoEventsText);
            return;
        }

        PanelText.Heading(Heading(Rows.Count));
        ImGuiHelpers.ScaledRelativeSameLine(TypeOffset);
        PanelText.Heading(TypeHeading);
        ImGuiHelpers.ScaledRelativeSameLine(TimeOffset);
        PanelText.Heading(TimeHeading);
        ImGuiHelpers.ScaledRelativeSameLine(PlayersOffset);
        PanelText.Heading(PlayersHeading);

        for (var index = 0; index < Rows.Count; index++)
            DrawEventRow(index, Rows[index]);
    }

    private void DrawEventRow(int index, EventRow row)
    {
        if (DefaultTagLabel.Row($"###EncounterEvent_{index}"))
            OpenEvent(row.Event);

        DefaultTagLabel.Event(row.Event, row.Name);
        ImGuiHelpers.ScaledRelativeSameLine(TypeOffset);
        DefaultTagLabel.Text(row.Type);
        ImGuiHelpers.ScaledRelativeSameLine(TimeOffset);
        DefaultTagLabel.Text(EncounterFormat.LocalTime(row.Event.Started));
        ImGuiHelpers.ScaledRelativeSameLine(PlayersOffset);
        DefaultTagLabel.Text(row.Event.PlayerCount.ToString());
    }
}
