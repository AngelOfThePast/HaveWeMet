using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;

namespace HaveWeMet;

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
    private readonly SoupWatcher Soup = new();
    private const long RejoinWindowMilliseconds = 900000;

    #endregion

    #region Properties

    private static FieldOpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().FieldOps;

    public int OpenFloorSetId => this.OpenEvent?.Type == EncounterEventType.DeepDungeonSet ? this.OpenEventId : 0;

    private bool IsInBaldesionArsenal => this.OpenEvent is { Type: EncounterEventType.FieldOpRaid, GameId: FieldOpRaids.BaldesionArsenalId };

    public bool IsInBozjaRaid => this.OpenEvent is { Type: EncounterEventType.FieldOpRaid } raid &&
                                 FieldOpRaids.IsBozjaRaid(raid.GameId);

    private int? StartingDeaths => this.RecordsDeaths ? 0 : null;

    #endregion

    #region Methods

    public void Dispose()
    {
        this.CloseEvent();
    }

    public static List<PlayerData> Admit(List<PlayerData> object_players, FieldOpFrame? frame)
    {
        if (frame == null)
        {
            return object_players;
        }

        if (Config.Tracking != FieldOpTracking.Party && Config.Tracking != FieldOpTracking.Events)
        {
            return object_players;
        }

        var admitted = object_players.Where(p => frame.PartyContentIds.Contains(p.ContentId))
                                     .ToList();
        if (Config.Tracking == FieldOpTracking.Events)
        {
            admitted = admitted.Union(AtTrackedEvent(object_players, frame))
                               .ToList();
        }

        return admitted;
    }

    public void SyncEvent(FieldOpFrame? frame)
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        var trackedEvent = currentEncounter is { HasEvents: true, SaveEncounter: true } ? TrackedEvent(frame) : null;
        if (!this.IsOpen(trackedEvent, currentEncounter))
        {
            this.CloseEvent();

            if (trackedEvent is not { } fieldOpEvent ||
                currentEncounter == null)
            {
                return;
            }

            this.OpenEvent = fieldOpEvent;
            this.OpenEventEncounterId = currentEncounter.Id;
            this.RecordsDeaths = currentEncounter.RecordsDeaths;
            this.OpenRaidSettings = fieldOpEvent.Type == EncounterEventType.FieldOpRaid ? DutySettings.ForRaid(fieldOpEvent.GameId) : null;
            var resumedEventId = this.ResumeEvent(currentEncounter, fieldOpEvent);
            this.OpenEventId = resumedEventId ?? RepositoryContext.EncounterEventRepository.CreateEvent(currentEncounter.Id, fieldOpEvent.Type, fieldOpEvent.GameId, Now(), this.StartingDeaths);
            if (this.IsInBaldesionArsenal)
            {
                this.Soup.Start(currentEncounter, resumedEventId != null);
            }

            FieldOpEvents.EnsureTag(fieldOpEvent.Type, fieldOpEvent.GameId);
        }
    }

    public bool IsOpenEvent(int event_id)
    {
        return this.OpenEvent != null &&
               this.OpenEventId == event_id;
    }

    public void MoveOpenEvent(int encounter_id)
    {
        this.LastClosed = null;
        if (this.OpenEventId != 0)
        {
            this.OpenEventEncounterId = encounter_id;
        }
    }

    public TrackingSettings? RaidSettingsFor(PlayerData player)
    {
        return this.OpenRaidSettings is { } settings &&
               this.OpenEvent is { } openEvent &&
               openEvent.IsPresent(player) ? settings : null;
    }

    public void RecordEvent(List<PlayerData> object_players, FieldOpFrame? frame, uint your_job_id, uint[] your_status_ids, HashSet<ulong> party_ids)
    {
        if (this.OpenEventId == 0 || frame == null)
        {
            return;
        }

        if (your_job_id != 0 && !this.YourJobIds.Contains(your_job_id))
        {
            this.YourJobIds.Add(your_job_id);
            RepositoryContext.EncounterEventRepository.SetYourJobs(this.OpenEventId, this.YourJobIds);
        }

        this.RecordPresence(object_players, frame);

        foreach (var partyPlayer in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(p => party_ids.Contains(p.ContentId) &&
                                                                                                     this.RecordedPlayerIds.Contains(p.Id)))
        {
            if (this.PartiedPlayerIds.Add(partyPlayer.Id))
            {
                RepositoryContext.EncounterEventRepository.SetInParty(this.OpenEventId, partyPlayer.Id);
            }
        }

        if (this.OpenEvent?.Type == EncounterEventType.FieldOpRaid)
        {
            RaidStatusProbe.Log(object_players, your_status_ids, Now());
        }
    }

    private static List<PlayerData> AtTrackedEvent(List<PlayerData> players, FieldOpFrame frame)
    {
        return TrackedEvent(frame) is { } trackedEvent
            ? players.Where(p => trackedEvent.IsPresent(p))
                     .ToList()
            : [];
    }

    private static FieldOpEvent? TrackedEvent(FieldOpFrame? frame)
    {
        return frame?.Event is { } fieldOpEvent &&
               IsTracked(fieldOpEvent) ? fieldOpEvent : null;
    }

    private static bool IsTracked(FieldOpEvent field_op_event)
    {
        return field_op_event.Type switch
        {
            EncounterEventType.NotoriousMonster => Config.TrackNotoriousMonsters,
            EncounterEventType.FieldOpRaid => DutySettings.ForRaid(field_op_event.GameId).AddEncounters,
            EncounterEventType.DeepDungeonSet => true,
            _ => Config.TrackCriticalEngagements,
        };
    }

    private bool IsOpen(FieldOpEvent? tracked_event, Encounter? encounter)
    {
        return this.OpenEvent?.Type == tracked_event?.Type &&
               this.OpenEvent?.GameId == tracked_event?.GameId &&
               this.OpenEventEncounterId == (encounter?.Id ?? 0);
    }

    private int? ResumeEvent(Encounter current_encounter, FieldOpEvent field_op_event)
    {
        var wasResumed = current_encounter.WasResumed;
        current_encounter.WasResumed = false;
        var lastEvent = RepositoryContext.EncounterEventRepository.GetEvents(current_encounter.Id).MaxBy(e => e.Started);
        if (lastEvent == null || lastEvent.Type != field_op_event.Type || lastEvent.GameId != field_op_event.GameId)
        {
            return null;
        }

        if (!wasResumed && !this.IsRejoin(lastEvent, current_encounter))
        {
            return null;
        }

        RepositoryContext.EncounterEventRepository.ReopenEvent(lastEvent.Id);
        this.YourJobIds.AddRange(lastEvent.YourJobIds);
        this.YourJobPairs.AddRange(lastEvent.YourJobPairs);
        this.RecordedPlayerIds.UnionWith(FieldOpEvents.Players(lastEvent.Id).Select(p => p.PlayerId));
        Plugin.PluginLog.Information($"[Tracking] Reopened event {lastEvent.Id} in encounter {current_encounter.Id}.");
        return lastEvent.Id;
    }

    private bool IsRejoin(EncounterEvent last, Encounter current_encounter)
    {
        return last.Type != EncounterEventType.DeepDungeonSet &&
               !last.Cleared &&
               this.LastClosed is { } closed &&
               closed.EventId == last.Id &&
               closed.EncounterId == current_encounter.Id &&
               Now() - closed.Ended <= RejoinWindowMilliseconds;
    }

    private void CloseEvent()
    {
        if (this.OpenEventId != 0)
        {
            var ended = Now();
            RepositoryContext.EncounterEventRepository.EndEvent(this.OpenEventId, ended);
            this.LastClosed = new ClosedEvent(this.OpenEventId, this.OpenEventEncounterId, ended);
        }

        this.OpenEvent = null;
        this.OpenEventId = 0;
        this.OpenEventEncounterId = 0;
        this.OpenRaidSettings = null;
        this.RecordedPlayerIds.Clear();
        this.PartiedPlayerIds.Clear();
        this.BossesSeenAlive.Clear();
        this.OpenEventCleared = false;
        this.YourJobIds.Clear();
        this.YourJobPairs.Clear();
        this.RecordedJobPairs.Clear();
    }

    public void WatchBosses()
    {
        if (this.OpenEventId == 0 ||
            this.OpenEvent?.Type is not (EncounterEventType.FieldOpRaid or EncounterEventType.NotoriousMonster))
        {
            return;
        }

        var npcs = Plugin.ObjectTable.OfType<IBattleNpc>()
                                     .ToList();

        if (!this.OpenEventCleared &&
            this.OpenEvent is { } openEvent &&
            BossNameIds(openEvent) is { Length: > 0 } bossNameIds)
        {
            var bosses = npcs.Where(n => bossNameIds.Contains(n.NameId))
                             .ToList();
            this.BossesSeenAlive.UnionWith(bosses.Where(b => b.CurrentHp > 0)
                                                 .Select(b => b.NameId));
            if (bosses.Count > 0 && this.BossesSeenAlive.Count == bossNameIds.Length && bosses.All(b => b.CurrentHp == 0))
            {
                this.MarkOpenEventCleared();
            }
        }

        if (this.IsInBaldesionArsenal)
        {
            this.Soup.Watch(npcs);
        }
    }

    private static uint[]? BossNameIds(FieldOpEvent field_op_event)
    {
        return field_op_event.Type == EncounterEventType.NotoriousMonster
        ? NotoriousMonsters.NameIds(field_op_event.GameId)
        : FieldOpRaids.FinalBossNameId(field_op_event.GameId) is { } bossNameId ? [bossNameId] : null;
    }

    public void MarkOpenRaidCleared()
    {
        if (this.OpenEventCleared ||
            this.OpenEvent is not { Type: EncounterEventType.FieldOpRaid } raid ||
            !FieldOpRaids.HasClearSignal(raid.GameId))
        {
            return;
        }

        this.MarkOpenEventCleared();
    }

    private void MarkOpenEventCleared()
    {
        this.OpenEventCleared = true;
        FieldOpEvents.SetCleared(this.OpenEventId, true);
        Plugin.PluginLog.Information($"[Tracking] Marked event {this.OpenEventId} cleared.");
    }

    public void RecordYourJobPair(JobPair pair)
    {
        if (this.OpenEventId == 0 || this.YourJobPairs.Contains(pair))
        {
            return;
        }

        this.YourJobPairs.Add(pair);
        RepositoryContext.EncounterEventRepository.SetYourJobPairs(this.OpenEventId, this.YourJobPairs);
    }

    public void RecordDeath(int player_id)
    {
        if (this.OpenEventId != 0 && this.RecordsDeaths && this.RecordedPlayerIds.Contains(player_id))
        {
            RepositoryContext.EncounterEventRepository.AddDeath(this.OpenEventId, player_id);
        }
    }

    public void RecordJob(int player_id, uint job_id)
    {
        if (this.OpenEventId != 0 && this.RecordedPlayerIds.Contains(player_id))
        {
            RepositoryContext.EncounterEventRepository.AddJob(this.OpenEventId, player_id, job_id);
            if (this.OpenEvent?.Type != EncounterEventType.FieldOpRaid &&
                ServiceContext.PlayerCacheService.GetPlayer(player_id) is { } player)
            {
                this.TallyVisitJobs([(player, job_id)]);
            }
        }
    }

    public void RecordYourDeath()
    {
        if (this.OpenEventId != 0 && this.RecordsDeaths)
        {
            RepositoryContext.EncounterEventRepository.AddYourDeath(this.OpenEventId);
        }
    }

    private void RecordPresence(List<PlayerData> object_players, FieldOpFrame frame)
    {
        if (this.OpenRaidSettings is { AddPlayers: false })
        {
            return;
        }

        var present = this.PresentAtOpenEvent(object_players, frame).DistinctBy(p => p.ContentId)
                                                                    .ToList();
        var jobsByContentId = present.ToDictionary(p => p.ContentId, p => p.ClassJob);
        var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
        var newPlayers = currentPlayers
            .Where(p => p.Id > 0 &&
                        jobsByContentId.ContainsKey(p.ContentId) &&
                        this.RecordedPlayerIds.Add(p.Id))
            .ToList();

        RepositoryContext.EncounterEventRepository.AddPlayers(this.OpenEventId, newPlayers.Select(p => (p.Id, jobsByContentId[p.ContentId])), this.StartingDeaths);
        if (this.OpenEvent?.Type == EncounterEventType.FieldOpRaid)
        {
            var now = Now();
            foreach (var newPlayer in newPlayers)
            {
                EncounterTallyService.RecordEventJob(newPlayer, jobsByContentId[newPlayer.ContentId], now);
            }
        }
        else
        {
            this.TallyVisitJobs(newPlayers.Select(p => (p, jobsByContentId[p.ContentId])));
        }

        if (this.IsInBaldesionArsenal)
        {
            this.Soup.MarkLateArrivals(newPlayers);
        }

        this.RecordJobPairs(present, currentPlayers);
    }

    private void RecordJobPairs(List<PlayerData> present, List<Player> current_players)
    {
        var playerIdsByContentId = current_players.Where(p => this.RecordedPlayerIds.Contains(p.Id))
                                                  .DistinctBy(p => p.ContentId)
                                                  .ToDictionary(p => p.ContentId, p => p.Id);
        foreach (var objectPlayer in present)
        {
            if (PhantomJobs.Of(objectPlayer.StatusIds) is not { } phantomJobId ||
                !playerIdsByContentId.TryGetValue(objectPlayer.ContentId, out var playerId))
            {
                continue;
            }

            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId);
            if (this.RecordedJobPairs.Add((playerId, pair)))
            {
                RepositoryContext.EncounterEventRepository.AddJobPair(this.OpenEventId, playerId, pair);
            }
        }
    }

    private void TallyVisitJobs(IEnumerable<(Player Player, uint JobId)> joined)
    {
        var now = Now();
        foreach (var (joinedPlayer, jobId) in joined)
        {
            if (!this.VisitJobsTallied.Add((this.OpenEventEncounterId, joinedPlayer.Id, JobRoleLookup.ResolveJob(jobId))))
            {
                continue;
            }

            EncounterTallyService.RecordEventJob(joinedPlayer, jobId, now);
            ServiceContext.PlayerCacheService.PopulateDerivedFields(joinedPlayer);
        }
    }

    private IEnumerable<PlayerData> PresentAtOpenEvent(List<PlayerData> object_players, FieldOpFrame frame)
    {
        var openEvent = this.OpenEvent!.Value;
        var present = object_players.Where(p => openEvent.IsPresent(p));
        return Config.Tracking == FieldOpTracking.Party
            ? present.Where(p => frame.PartyContentIds.Contains(p.ContentId))
            : present;
    }

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    #endregion

    #region Nested Classes

    private readonly record struct ClosedEvent(int EventId, int EncounterId, long Ended);

    #endregion
}
