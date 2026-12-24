using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class FieldOpService
{
    #region Fields

    private const long RejoinWindowMilliseconds = 900000;

    #endregion

    #region Properties

    private HashSet<int> RecordedPlayerIds { get; } = [];
    private HashSet<int> PartiedPlayerIds { get; } = [];
    private List<uint> YourJobIds { get; } = [];
    private List<JobPair> YourJobPairs { get; } = [];
    private HashSet<(int PlayerId, JobPair Pair)> RecordedJobPairs { get; } = [];
    private HashSet<(int VisitId, int PlayerId, uint JobId)> VisitJobsTallied { get; } = [];
    private FieldOpEvent? OpenEvent { get; set; }
    private ClosedEvent? LastClosed { get; set; }
    private int OpenEventId { get; set; }
    private int OpenEventEncounterId { get; set; }
    private bool RecordsDeaths { get; set; }
    private TrackingSettings? OpenRaidSettings { get; set; }
    private HashSet<uint> BossesSeenAlive { get; } = [];
    private bool OpenEventCleared { get; set; }
    private SoupWatcher Soup { get; } = new();

    private static FieldOpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().FieldOps;

    public int OpenFloorSetId => this.OpenEvent?.Type == EncounterEventType.DeepDungeonSet ? this.OpenEventId : 0;

    private bool IsInRaid => this.OpenEvent?.Type == EncounterEventType.FieldOpRaid;

    private bool IsInBaldesionArsenal => this.IsInRaid && this.OpenEvent?.GameId == FieldOpRaids.BaldesionArsenalId;

    public bool IsInBozjaRaid => this.IsInRaid && FieldOpRaids.IsBozjaRaid(this.OpenEvent!.Value.GameId);

    private int? StartingDeaths => this.RecordsDeaths ? 0 : null;

    #endregion

    #region Start and Stop

    public void Dispose() => this.CloseEvent();

    #endregion

    #region Get

    public static List<PlayerData> Admit(List<PlayerData> object_players, FieldOpFrame? frame)
    {
        var admitsEveryone = Config.Tracking != FieldOpTracking.Party && Config.Tracking != FieldOpTracking.Events;
        if (frame == null || admitsEveryone)
        {
            return object_players;
        }

        var admitted = object_players.Where(p => frame.PartyContentIds.Contains(p.ContentId));
        if (Config.Tracking == FieldOpTracking.Events)
        {
            admitted = admitted.Union(AtTrackedEvent(object_players, frame));
        }

        return admitted.ToList();
    }

    private static List<PlayerData> AtTrackedEvent(List<PlayerData> object_players, FieldOpFrame frame)
    {
        var trackedEvent = TrackedEvent(frame);
        return trackedEvent == null ? [] : object_players.Where(p => trackedEvent.Value.IsPresent(p))
                                                         .ToList();
    }

    public bool IsOpenEvent(int event_id)
    {
        return this.OpenEvent != null && this.OpenEventId == event_id;
    }

    public TrackingSettings? RaidSettingsFor(PlayerData player)
    {
        return this.OpenEvent?.IsPresent(player) == true ? this.OpenRaidSettings : null;
    }

    #endregion

    #region Add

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

        var recordedParty = ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(p => party_ids.Contains(p.ContentId) && this.RecordedPlayerIds.Contains(p.Id));
        foreach (var partyPlayer in recordedParty.Where(p => this.PartiedPlayerIds.Add(p.Id)))
        {
            RepositoryContext.EncounterEventRepository.SetInParty(this.OpenEventId, partyPlayer.Id);
        }

#if DEBUG
        if (this.IsInRaid)
        {
            RaidStatusProbe.Log(object_players, your_status_ids, Now());
        }
#endif
    }

    private void RecordPresence(List<PlayerData> object_players, FieldOpFrame frame)
    {
        if (this.OpenRaidSettings?.AddPlayers == false)
        {
            return;
        }

        var present = this.PresentAtOpenEvent(object_players, frame).DistinctBy(p => p.ContentId)
                                                                    .ToList();
        var jobsByContentId = present.ToDictionary(p => p.ContentId, p => p.ClassJob);
        var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
        var newPlayers = currentPlayers.Where(p => p.Id > 0 && jobsByContentId.ContainsKey(p.ContentId) && this.RecordedPlayerIds.Add(p.Id))
                                       .ToList();

        RepositoryContext.EncounterEventRepository.AddPlayers(this.OpenEventId, newPlayers.Select(p => (p.Id, jobsByContentId[p.ContentId])), this.StartingDeaths);
        if (this.IsInRaid)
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
        foreach (var objectPlayer in present.Where(p => playerIdsByContentId.ContainsKey(p.ContentId)))
        {
            var playerId = playerIdsByContentId[objectPlayer.ContentId];
            var phantomJobId = PhantomJobs.Of(objectPlayer.StatusIds);
            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId ?? 0);
            if (phantomJobId != null && this.RecordedJobPairs.Add((playerId, pair)))
            {
                RepositoryContext.EncounterEventRepository.AddJobPair(this.OpenEventId, playerId, pair);
            }
        }
    }

    private IEnumerable<PlayerData> PresentAtOpenEvent(List<PlayerData> object_players, FieldOpFrame frame)
    {
        var openEvent = this.OpenEvent!.Value;
        return object_players.Where(p => openEvent.IsPresent(p) && (Config.Tracking != FieldOpTracking.Party || frame.PartyContentIds.Contains(p.ContentId)));
    }

    public void RecordYourJobPair(JobPair pair)
    {
        if (this.OpenEventId != 0 && !this.YourJobPairs.Contains(pair))
        {
            this.YourJobPairs.Add(pair);
            RepositoryContext.EncounterEventRepository.SetYourJobPairs(this.OpenEventId, this.YourJobPairs);
        }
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
            var changedPlayer = ServiceContext.PlayerCacheService.GetPlayer(player_id);
            if (changedPlayer != null && !this.IsInRaid)
            {
                this.TallyVisitJobs([(changedPlayer, job_id)]);
            }
        }
    }

    private void TallyVisitJobs(IEnumerable<(Player Player, uint JobId)> joined)
    {
        if (this.OpenEvent == null || !FieldOpEvents.VisitEventTypes.Contains(this.OpenEvent.Value.Type))
        {
            return;
        }

        var now = Now();
        foreach (var (joinedPlayer, jobId) in joined.Where(j => this.VisitJobsTallied.Add((this.OpenEventEncounterId, j.Player.Id, JobRoleLookup.ResolveJob(j.JobId)))))
        {
            EncounterTallyService.RecordEventJob(joinedPlayer, jobId, now);
            ServiceContext.PlayerCacheService.PopulateDerivedFields(joinedPlayer);
        }
    }

    public void RecordYourDeath()
    {
        if (this.OpenEventId != 0 && this.RecordsDeaths)
        {
            RepositoryContext.EncounterEventRepository.AddYourDeath(this.OpenEventId);
        }
    }

    #endregion

    #region Update

    public void SyncEvent(FieldOpFrame? frame)
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        var tracksEvents = currentEncounter != null && currentEncounter.HasEvents && currentEncounter.SaveEncounter;
        var trackedEvent = tracksEvents ? TrackedEvent(frame) : null;
        if (!this.IsOpen(trackedEvent, currentEncounter))
        {
            this.CloseEvent();
            if (trackedEvent != null && currentEncounter != null)
            {
                this.StartEvent(trackedEvent.Value, currentEncounter);
            }
        }
    }

    private void StartEvent(FieldOpEvent field_op_event, Encounter current_encounter)
    {
        this.OpenEvent = field_op_event;
        this.OpenEventEncounterId = current_encounter.Id;
        this.RememberTalliedJobs(current_encounter.Id);
        this.RecordsDeaths = current_encounter.RecordsDeaths;
        this.OpenRaidSettings = this.IsInRaid ? DutySettings.ForRaid(field_op_event.GameId) : null;
        var resumedEventId = this.ResumeEvent(current_encounter, field_op_event);
        this.OpenEventId = resumedEventId ?? RepositoryContext.EncounterEventRepository.CreateEvent(current_encounter.Id, field_op_event.Type, field_op_event.GameId, Now(), this.StartingDeaths);
        if (this.IsInBaldesionArsenal)
        {
            this.Soup.Start(current_encounter, resumedEventId != null);
        }

        FieldOpEvents.EnsureTag(field_op_event.Type, field_op_event.GameId);
    }

    // A visit carried on after a reload, or joined to an earlier one, has classes that already count.
    private void RememberTalliedJobs(int visit_id)
    {
        var savedJobs = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes)
                                                                  .Where(e => e.EncounterId == visit_id)
                                                                  .SelectMany(e => e.JobIds.Select(j => (visit_id, e.Owner, JobRoleLookup.ResolveJob(j))));
        this.VisitJobsTallied.UnionWith(savedJobs);
    }

    private int? ResumeEvent(Encounter current_encounter, FieldOpEvent field_op_event)
    {
        var wasResumed = current_encounter.WasResumed;
        current_encounter.WasResumed = false;
        var lastEvent = RepositoryContext.EncounterEventRepository.GetEvents(current_encounter.Id).MaxBy(e => e.Started);
        var isSameEvent = lastEvent != null && lastEvent.Type == field_op_event.Type && lastEvent.GameId == field_op_event.GameId;
        if (lastEvent == null || !isSameEvent || (!wasResumed && !this.IsRejoin(lastEvent, current_encounter)))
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

    private bool IsRejoin(EncounterEvent last_event, Encounter current_encounter)
    {
        var isLastClosed = this.LastClosed?.EventId == last_event.Id && this.LastClosed?.EncounterId == current_encounter.Id;
        return isLastClosed && last_event.Type != EncounterEventType.DeepDungeonSet && !last_event.Cleared && Now() - this.LastClosed!.Value.Ended <= RejoinWindowMilliseconds;
    }

    private bool IsOpen(FieldOpEvent? tracked_event, Encounter? encounter)
    {
        return this.OpenEvent?.Type == tracked_event?.Type &&
               this.OpenEvent?.GameId == tracked_event?.GameId &&
               this.OpenEventEncounterId == (encounter?.Id ?? 0);
    }

    public void MoveOpenEvent(int encounter_id)
    {
        this.LastClosed = null;
        if (this.OpenEventId != 0)
        {
            this.OpenEventEncounterId = encounter_id;
            this.RememberTalliedJobs(encounter_id);
        }
    }

    public void WatchBosses()
    {
        var hasBosses = this.IsInRaid || this.OpenEvent?.Type == EncounterEventType.NotoriousMonster;
        if (this.OpenEventId == 0 || !hasBosses)
        {
            return;
        }

        var npcs = FieldOpReader.ReadBattleNpcs();
        var bossNameIds = this.OpenEventCleared ? [] : BossNameIds(this.OpenEvent!.Value);
        var bosses = npcs.Where(n => bossNameIds.Contains(n.NameId))
                         .ToList();
        this.BossesSeenAlive.UnionWith(bosses.Where(b => b.CurrentHp > 0)
                                             .Select(b => b.NameId));
        if (bosses.Count > 0 && this.BossesSeenAlive.Count == bossNameIds.Length && bosses.All(b => b.CurrentHp == 0))
        {
            this.MarkOpenEventCleared();
        }

        if (this.IsInBaldesionArsenal)
        {
            this.Soup.Watch(npcs);
        }
    }

    private static uint[] BossNameIds(FieldOpEvent field_op_event)
    {
        if (field_op_event.Type == EncounterEventType.NotoriousMonster)
        {
            return NotoriousMonsters.NameIds(field_op_event.GameId) ?? [];
        }

        var finalBossId = FieldOpRaids.FinalBossNameId(field_op_event.GameId);
        return finalBossId == null ? [] : [finalBossId.Value];
    }

    public void MarkOpenRaidCleared()
    {
        if (this.IsInRaid && !this.OpenEventCleared && FieldOpRaids.HasClearSignal(this.OpenEvent!.Value.GameId))
        {
            this.MarkOpenEventCleared();
        }
    }

    private void MarkOpenEventCleared()
    {
        this.OpenEventCleared = true;
        FieldOpEvents.SetCleared(this.OpenEventId, true);
        Plugin.PluginLog.Information($"[Tracking] Marked event {this.OpenEventId} cleared.");
    }

    #endregion

    #region Helpers

    private static FieldOpEvent? TrackedEvent(FieldOpFrame? frame)
    {
        return frame?.Event != null && IsTracked(frame.Event.Value) ? frame.Event : null;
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

    private static long Now() => Clock.Now;

    #endregion

    #region Nested Classes

    private readonly record struct ClosedEvent(int EventId, int EncounterId, long Ended);

    #endregion
}
