using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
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
    private const float PlayerNameOffset = 2f;
    private const string TypeHeading = "Type";
    private const string TimeHeading = "Time";
    private const string PlayersHeading = "Players";
    private const string BackLabel = "Back to Events";
    private const string NoEventsText = "No events were recorded on this visit.";

    private readonly Action<int> OpenPlayer;
    private List<EventRow> Rows = [];
    private EventRow? OpenedEvent;
    private List<Player> OpenedEventPlayers = [];

    public EncounterEventsComponent(Action<int> openPlayer)
    {
        OpenPlayer = openPlayer;
    }

    public static string Heading(int count) => $"Events ({count})";

    public int Count => Rows.Count;

    public void Load(int encounterId)
    {
        Rows = FieldOpEvents.ForEncounter(encounterId)
            .Select(encounterEvent => new EventRow(encounterEvent, FieldOpEvents.Name(encounterEvent), FieldOpEvents.TypeName(encounterEvent.Type)))
            .ToList();
        OpenedEvent = null;
        OpenedEventPlayers = [];
    }

    public void Draw()
    {
        if (OpenedEvent is { } openedEvent)
            DrawEventPlayers(openedEvent);
        else
            DrawEvents();
    }

    private void DrawEvents()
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
            OpenEvent(row);

        DefaultTagLabel.Text(row.Name);
        ImGuiHelpers.ScaledRelativeSameLine(TypeOffset);
        DefaultTagLabel.Text(row.Type);
        ImGuiHelpers.ScaledRelativeSameLine(TimeOffset);
        DefaultTagLabel.Text(EncounterFormat.LocalTime(row.Event.Started));
        ImGuiHelpers.ScaledRelativeSameLine(PlayersOffset);
        DefaultTagLabel.Text(row.Event.PlayerCount.ToString());
    }

    private void OpenEvent(EventRow row)
    {
        OpenedEvent = row;
        OpenedEventPlayers = FieldOpEvents.PlayerIds(row.Event.Id)
            .Select(ServiceContext.PlayerCacheService.GetPlayer)
            .OfType<Player>()
            .OrderBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void DrawEventPlayers(EventRow row)
    {
        if (GlassControls.Button(BackLabel))
        {
            OpenedEvent = null;
            return;
        }

        PanelText.SectionBreak();
        PanelText.LabelValue(row.Type, row.Name);
        PanelText.LabelValue(PanelLabels.Date, EncounterFormat.LocalTime(row.Event.Started));
        if (row.Event.Ended > 0)
            PanelText.LabelValue(Resource.Language.Duration, EncounterFormat.Duration(row.Event.Started, row.Event.Ended));

        PanelText.SectionBreak();
        PanelText.Heading(PanelLabels.Players(OpenedEventPlayers.Count));
        for (var index = 0; index < OpenedEventPlayers.Count; index++)
        {
            var player = OpenedEventPlayers[index];
            if (DefaultTagLabel.Row($"###EncounterEventPlayer_{index}"))
                OpenPlayer(player.Id);

            PlayerNameText.DrawInPillRow(player, PlayerNameOffset);
        }
    }
}
