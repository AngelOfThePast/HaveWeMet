using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class FieldOpService
{
    private readonly HashSet<int> RecordedPlayerIds = [];
    private FieldOpEvent? OpenEvent;
    private int OpenEventId;
    private int OpenEventEncounterId;

    private static FieldOpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().FieldOps;

    public void Dispose() => CloseEvent();

    public static List<PlayerData> Admit(List<PlayerData> objectPlayers, FieldOpFrame? frame)
    {
        if (frame == null)
            return objectPlayers;

        return Config.Tracking switch
        {
            FieldOpTracking.Party => InParty(objectPlayers, frame),
            FieldOpTracking.Events => AtTrackedEvent(objectPlayers, frame),
            _ => objectPlayers,
        };
    }

    public void RecordEvent(List<PlayerData> objectPlayers, FieldOpFrame? frame)
    {
        var encounter = ServiceContext.EncounterService.CurrentEncounter;
        var trackedEvent = encounter is { IsFieldOp: true, SaveEncounter: true } ? TrackedEvent(frame) : null;
        if (!IsOpen(trackedEvent, encounter))
        {
            CloseEvent();
            OpenNewEvent(trackedEvent, encounter);
        }

        if (OpenEventId != 0 && frame != null)
            RecordPresence(objectPlayers, frame);
    }

    private static List<PlayerData> InParty(List<PlayerData> players, FieldOpFrame frame) =>
        players.Where(player => frame.PartyContentIds.Contains(player.ContentId)).ToList();

    private static List<PlayerData> AtTrackedEvent(List<PlayerData> players, FieldOpFrame frame) =>
        TrackedEvent(frame) is { } trackedEvent
            ? players.Where(player => trackedEvent.IsPresent(player.Position)).ToList()
            : [];

    private static FieldOpEvent? TrackedEvent(FieldOpFrame? frame) =>
        frame?.Event is { } fieldOpEvent && IsTracked(fieldOpEvent.Type) ? fieldOpEvent : null;

    private static bool IsTracked(EncounterEventType type) => type switch
    {
        EncounterEventType.Fate => Config.TrackFates,
        EncounterEventType.NotoriousMonster => Config.TrackNotoriousMonsters,
        _ => Config.TrackCriticalEngagements,
    };

    private bool IsOpen(FieldOpEvent? trackedEvent, Encounter? encounter) =>
        OpenEvent?.Type == trackedEvent?.Type &&
        OpenEvent?.GameId == trackedEvent?.GameId &&
        OpenEventEncounterId == (encounter?.Id ?? 0);

    private void OpenNewEvent(FieldOpEvent? trackedEvent, Encounter? encounter)
    {
        if (trackedEvent is not { } fieldOpEvent || encounter == null)
            return;

        OpenEvent = fieldOpEvent;
        OpenEventEncounterId = encounter.Id;
        OpenEventId = RepositoryContext.EncounterEventRepository.CreateEvent(encounter.Id, fieldOpEvent.Type, fieldOpEvent.GameId, Now());
    }

    private void CloseEvent()
    {
        if (OpenEventId != 0)
            RepositoryContext.EncounterEventRepository.EndEvent(OpenEventId, Now());

        OpenEvent = null;
        OpenEventId = 0;
        OpenEventEncounterId = 0;
        RecordedPlayerIds.Clear();
    }

    private void RecordPresence(List<PlayerData> objectPlayers, FieldOpFrame frame)
    {
        var present = PresentAtOpenEvent(objectPlayers, frame).Select(player => player.ContentId).ToHashSet();
        var newPlayerIds = ServiceContext.PlayerCacheService.GetCurrentPlayers()
            .Where(player => player.Id > 0 && present.Contains(player.ContentId))
            .Select(player => player.Id)
            .Where(RecordedPlayerIds.Add)
            .ToList();

        RepositoryContext.EncounterEventRepository.AddPlayers(OpenEventId, newPlayerIds);
    }

    private IEnumerable<PlayerData> PresentAtOpenEvent(List<PlayerData> objectPlayers, FieldOpFrame frame)
    {
        var openEvent = OpenEvent!.Value;
        var present = objectPlayers.Where(player => openEvent.IsPresent(player.Position));
        return Config.Tracking == FieldOpTracking.Party
            ? present.Where(player => frame.PartyContentIds.Contains(player.ContentId))
            : present;
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
