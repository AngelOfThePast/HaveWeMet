using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Domain;

public class FieldOpService
{
    #region Fields

    private readonly HashSet<int> RecordedPlayerIds = [];
    private readonly HashSet<int> PartiedPlayerIds = [];
    private readonly List<uint> YourJobIds = [];
    private readonly List<JobPair> YourJobPairs = [];
    private readonly HashSet<(int PlayerId, JobPair Pair)> RecordedJobPairs = [];
    private readonly HashSet<(int VisitId, int PlayerId, uint JobId)> VisitJobsTallied = [];
    private FieldOpEvent? OpenEvent;
    private ClosedEvent? LastClosed;
    private int OpenEventId;
    private int OpenEventEncounterId;
    private bool RecordsDeaths;
    private TrackingSettings? OpenRaidSettings;
    private readonly HashSet<uint> BossesSeenAlive = [];
    private bool OpenEventCleared;
    private readonly SoupWatch Soup = new();
    private const long RejoinWindowMilliseconds = 900000;

    #endregion

    #region Properties

    private static FieldOpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().FieldOps;

    public int OpenFloorSetId => OpenEvent?.Type == EncounterEventType.DeepDungeonSet ? OpenEventId : 0;

    private bool IsInBaldesionArsenal => OpenEvent is { Type: EncounterEventType.FieldOpRaid, GameId: FieldOpRaids.BaldesionArsenalId };

    public bool IsInBozjaRaid => OpenEvent is { Type: EncounterEventType.FieldOpRaid } raid && FieldOpRaids.IsBozjaRaid(raid.GameId);

    private int? StartingDeaths => RecordsDeaths ? 0 : null;

    #endregion

    #region Methods

    public void Dispose() => CloseEvent();

    public static List<PlayerData> Admit(List<PlayerData> objectPlayers, FieldOpFrame? frame)
    {
        if (frame == null)
        {
            return objectPlayers;
        }

        return Config.Tracking switch
        {
            FieldOpTracking.Party => InParty(objectPlayers, frame),
            FieldOpTracking.Events => InParty(objectPlayers, frame).Union(AtTrackedEvent(objectPlayers, frame)).ToList(),
            _ => objectPlayers,
        };
    }

    public void SyncEvent(FieldOpFrame? frame)
    {
        var encounter = ServiceContext.EncounterService.CurrentEncounter;
        var trackedEvent = encounter is { HasEvents: true, SaveEncounter: true } ? TrackedEvent(frame) : null;
        if (!IsOpen(trackedEvent, encounter))
        {
            CloseEvent();
            OpenNewEvent(trackedEvent, encounter);
        }
    }

    public bool IsOpenEvent(int eventId) => OpenEvent != null && OpenEventId == eventId;

    public void MoveOpenEvent(int encounterId)
    {
        LastClosed = null;
        if (OpenEventId != 0)
        {
            OpenEventEncounterId = encounterId;
        }
    }

    public TrackingSettings? RaidSettingsFor(PlayerData player) =>
        OpenRaidSettings is { } settings && OpenEvent is { } openEvent && openEvent.IsPresent(player) ? settings : null;

    public void RecordEvent(List<PlayerData> objectPlayers, FieldOpFrame? frame, uint yourJobId, uint[] yourStatusIds, HashSet<ulong> partyIds)
    {
        if (OpenEventId == 0 || frame == null)
        {
            return;
        }

        RecordYourJob(yourJobId);
        RecordPresence(objectPlayers, frame);
        RecordPartyMembers(partyIds);
        if (OpenEvent?.Type == EncounterEventType.FieldOpRaid)
        {
            RaidStatusProbe.Log(objectPlayers, yourStatusIds, Now());
        }
    }

    private static List<PlayerData> InParty(List<PlayerData> players, FieldOpFrame frame) =>
        players.Where(player => frame.PartyContentIds.Contains(player.ContentId)).ToList();

    private static List<PlayerData> AtTrackedEvent(List<PlayerData> players, FieldOpFrame frame) =>
        TrackedEvent(frame) is { } trackedEvent
            ? players.Where(player => trackedEvent.IsPresent(player)).ToList()
            : [];

    private static FieldOpEvent? TrackedEvent(FieldOpFrame? frame) =>
        frame?.Event is { } fieldOpEvent && IsTracked(fieldOpEvent) ? fieldOpEvent : null;

    private static bool IsTracked(FieldOpEvent fieldOpEvent) => fieldOpEvent.Type switch
    {
        EncounterEventType.NotoriousMonster => Config.TrackNotoriousMonsters,
        EncounterEventType.FieldOpRaid => DutySettings.ForRaid(fieldOpEvent.GameId).AddEncounters,
        EncounterEventType.DeepDungeonSet => true,
        _ => Config.TrackCriticalEngagements,
    };

    private bool IsOpen(FieldOpEvent? trackedEvent, Encounter? encounter) =>
        OpenEvent?.Type == trackedEvent?.Type &&
        OpenEvent?.GameId == trackedEvent?.GameId &&
        OpenEventEncounterId == (encounter?.Id ?? 0);

    private void OpenNewEvent(FieldOpEvent? trackedEvent, Encounter? encounter)
    {
        if (trackedEvent is not { } fieldOpEvent || encounter == null)
        {
            return;
        }

        OpenEvent = fieldOpEvent;
        OpenEventEncounterId = encounter.Id;
        RecordsDeaths = encounter.RecordsDeaths;
        OpenRaidSettings = fieldOpEvent.Type == EncounterEventType.FieldOpRaid ? DutySettings.ForRaid(fieldOpEvent.GameId) : null;
        var resumedEventId = ResumeEvent(encounter, fieldOpEvent);
        OpenEventId = resumedEventId ?? RepositoryContext.EncounterEventRepository.CreateEvent(encounter.Id, fieldOpEvent.Type, fieldOpEvent.GameId, Now(), StartingDeaths);
        if (IsInBaldesionArsenal)
        {
            Soup.Start(encounter, resumedEventId != null);
        }

        FieldOpEvents.EnsureTag(fieldOpEvent.Type, fieldOpEvent.GameId);
    }

    private int? ResumeEvent(Encounter encounter, FieldOpEvent fieldOpEvent)
    {
        var wasResumed = encounter.WasResumed;
        encounter.WasResumed = false;
        var last = RepositoryContext.EncounterEventRepository.GetEvents(encounter.Id).MaxBy(encounterEvent => encounterEvent.Started);
        if (last == null || last.Type != fieldOpEvent.Type || last.GameId != fieldOpEvent.GameId)
        {
            return null;
        }

        if (!wasResumed && !IsRejoin(last, encounter))
        {
            return null;
        }

        RepositoryContext.EncounterEventRepository.ReopenEvent(last.Id);
        YourJobIds.AddRange(last.YourJobIds);
        YourJobPairs.AddRange(last.YourJobPairs);
        RecordedPlayerIds.UnionWith(FieldOpEvents.Players(last.Id).Select(player => player.PlayerId));
        Plugin.PluginLog.Information($"[Tracking] Reopened event {last.Id} in encounter {encounter.Id}.");
        return last.Id;
    }

    private bool IsRejoin(EncounterEvent last, Encounter encounter) =>
        last.Type != EncounterEventType.DeepDungeonSet && !last.Cleared &&
        LastClosed is { } closed && closed.EventId == last.Id && closed.EncounterId == encounter.Id &&
        Now() - closed.Ended <= RejoinWindowMilliseconds;

    private void CloseEvent()
    {
        if (OpenEventId != 0)
        {
            var ended = Now();
            RepositoryContext.EncounterEventRepository.EndEvent(OpenEventId, ended);
            LastClosed = new ClosedEvent(OpenEventId, OpenEventEncounterId, ended);
        }

        OpenEvent = null;
        OpenEventId = 0;
        OpenEventEncounterId = 0;
        OpenRaidSettings = null;
        RecordedPlayerIds.Clear();
        PartiedPlayerIds.Clear();
        BossesSeenAlive.Clear();
        OpenEventCleared = false;
        YourJobIds.Clear();
        YourJobPairs.Clear();
        RecordedJobPairs.Clear();
    }

    public void WatchBosses()
    {
        if (OpenEventId == 0 || OpenEvent?.Type is not (EncounterEventType.FieldOpRaid or EncounterEventType.NotoriousMonster))
        {
            return;
        }

        var npcs = Plugin.ObjectTable.OfType<IBattleNpc>().ToList();
        WatchBossDeaths(npcs);
        if (IsInBaldesionArsenal)
        {
            Soup.Watch(npcs);
        }
    }

    private void WatchBossDeaths(List<IBattleNpc> npcs)
    {
        if (OpenEventCleared || OpenEvent is not { } openEvent || BossNameIds(openEvent) is not { Length: > 0 } bossNameIds)
        {
            return;
        }

        var bosses = npcs.Where(npc => bossNameIds.Contains(npc.NameId)).ToList();
        BossesSeenAlive.UnionWith(bosses.Where(boss => boss.CurrentHp > 0).Select(boss => boss.NameId));
        if (bosses.Count > 0 && BossesSeenAlive.Count == bossNameIds.Length && bosses.All(boss => boss.CurrentHp == 0))
        {
            MarkOpenEventCleared();
        }
    }

    private static uint[]? BossNameIds(FieldOpEvent fieldOpEvent) => fieldOpEvent.Type == EncounterEventType.NotoriousMonster
        ? NotoriousMonsters.NameIds(fieldOpEvent.GameId)
        : FieldOpRaids.FinalBossNameId(fieldOpEvent.GameId) is { } bossNameId ? [bossNameId] : null;

    public void MarkOpenRaidCleared()
    {
        if (OpenEventCleared || OpenEvent is not { Type: EncounterEventType.FieldOpRaid } raid || !FieldOpRaids.HasClearSignal(raid.GameId))
        {
            return;
        }

        MarkOpenEventCleared();
    }

    private void MarkOpenEventCleared()
    {
        OpenEventCleared = true;
        FieldOpEvents.SetCleared(OpenEventId, true);
        Plugin.PluginLog.Information($"[Tracking] Marked event {OpenEventId} cleared.");
    }

    public void RecordYourJobPair(JobPair pair)
    {
        if (OpenEventId == 0 || YourJobPairs.Contains(pair))
        {
            return;
        }

        YourJobPairs.Add(pair);
        RepositoryContext.EncounterEventRepository.SetYourJobPairs(OpenEventId, YourJobPairs);
    }

    private void RecordYourJob(uint jobId)
    {
        if (jobId == 0 || YourJobIds.Contains(jobId))
        {
            return;
        }

        YourJobIds.Add(jobId);
        RepositoryContext.EncounterEventRepository.SetYourJobs(OpenEventId, YourJobIds);
    }

    public void RecordDeath(int playerId)
    {
        if (OpenEventId != 0 && RecordsDeaths && RecordedPlayerIds.Contains(playerId))
        {
            RepositoryContext.EncounterEventRepository.AddDeath(OpenEventId, playerId);
        }
    }

    public void RecordJob(int playerId, uint jobId)
    {
        if (OpenEventId != 0 && RecordedPlayerIds.Contains(playerId))
        {
            RepositoryContext.EncounterEventRepository.AddJob(OpenEventId, playerId, jobId);
            if (OpenEvent?.Type != EncounterEventType.FieldOpRaid && ServiceContext.PlayerCacheService.GetPlayer(playerId) is { } player)
            {
                TallyVisitJobs([(player, jobId)]);
            }
        }
    }

    public void RecordYourDeath()
    {
        if (OpenEventId != 0 && RecordsDeaths)
        {
            RepositoryContext.EncounterEventRepository.AddYourDeath(OpenEventId);
        }
    }

    private void RecordPresence(List<PlayerData> objectPlayers, FieldOpFrame frame)
    {
        if (OpenRaidSettings is { AddPlayers: false })
        {
            return;
        }

        var present = PresentAtOpenEvent(objectPlayers, frame).DistinctBy(player => player.ContentId).ToList();
        var jobsByContentId = present.ToDictionary(player => player.ContentId, player => player.ClassJob);
        var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
        var newPlayers = currentPlayers
            .Where(player => player.Id > 0 && jobsByContentId.ContainsKey(player.ContentId) && RecordedPlayerIds.Add(player.Id))
            .ToList();

        RepositoryContext.EncounterEventRepository.AddPlayers(OpenEventId, newPlayers.Select(player => (player.Id, jobsByContentId[player.ContentId])), StartingDeaths);
        if (OpenEvent?.Type == EncounterEventType.FieldOpRaid)
        {
            TallyRaidJobs(newPlayers, jobsByContentId);
        }
        else
        {
            TallyVisitJobs(newPlayers.Select(player => (player, jobsByContentId[player.ContentId])));
        }

        if (IsInBaldesionArsenal)
        {
            Soup.MarkLateArrivals(newPlayers);
        }

        RecordJobPairs(present, currentPlayers);
    }

    private void RecordPartyMembers(HashSet<ulong> partyIds)
    {
        foreach (var player in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(player => partyIds.Contains(player.ContentId) && RecordedPlayerIds.Contains(player.Id)))
        {
            if (PartiedPlayerIds.Add(player.Id))
            {
                RepositoryContext.EncounterEventRepository.SetInParty(OpenEventId, player.Id);
            }
        }
    }

    private void RecordJobPairs(List<PlayerData> present, List<Player> currentPlayers)
    {
        var playerIdsByContentId = currentPlayers.Where(player => RecordedPlayerIds.Contains(player.Id)).DistinctBy(player => player.ContentId).ToDictionary(player => player.ContentId, player => player.Id);
        foreach (var objectPlayer in present)
        {
            if (PhantomJobs.Of(objectPlayer.StatusIds) is not { } phantomJobId || !playerIdsByContentId.TryGetValue(objectPlayer.ContentId, out var playerId))
            {
                continue;
            }

            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId);
            if (RecordedJobPairs.Add((playerId, pair)))
            {
                RepositoryContext.EncounterEventRepository.AddJobPair(OpenEventId, playerId, pair);
            }
        }
    }

    private void TallyVisitJobs(IEnumerable<(Player Player, uint JobId)> joined)
    {
        var now = Now();
        foreach (var (player, jobId) in joined)
        {
            if (!VisitJobsTallied.Add((OpenEventEncounterId, player.Id, JobRoleData.ResolveJob(jobId))))
            {
                continue;
            }

            EncounterTallyService.RecordEventJob(player, jobId, now);
            ServiceContext.PlayerCacheService.PopulateDerivedFields(player);
        }
    }

    private static void TallyRaidJobs(List<Player> players, Dictionary<ulong, uint> jobsByContentId)
    {
        var now = Now();
        foreach (var player in players)
        {
            EncounterTallyService.RecordEventJob(player, jobsByContentId[player.ContentId], now);
        }
    }

    private IEnumerable<PlayerData> PresentAtOpenEvent(List<PlayerData> objectPlayers, FieldOpFrame frame)
    {
        var openEvent = OpenEvent!.Value;
        var present = objectPlayers.Where(player => openEvent.IsPresent(player));
        return Config.Tracking == FieldOpTracking.Party
            ? present.Where(player => frame.PartyContentIds.Contains(player.ContentId))
            : present;
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    #endregion

    #region Nested Classes

    private readonly record struct ClosedEvent(int EventId, int EncounterId, long Ended);

    #endregion
}
