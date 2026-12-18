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
    private readonly SoupWatch Soup = new();
    private const long RejoinWindowMilliseconds = 900000;

    #endregion

    #region Properties

    private static FieldOpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().FieldOps;

    public int OpenFloorSetId => this.OpenEvent?.Type == EncounterEventType.DeepDungeonSet ? this.OpenEventId : 0;

    private bool IsInBaldesionArsenal => this.OpenEvent is { Type: EncounterEventType.FieldOpRaid, GameId: FieldOpRaids.BaldesionArsenalId };

    public bool IsInBozjaRaid => this.OpenEvent is { Type: EncounterEventType.FieldOpRaid } raid && FieldOpRaids.IsBozjaRaid(raid.GameId);

    private int? StartingDeaths => this.RecordsDeaths ? 0 : null;

    #endregion

    #region Methods

    public void Dispose() => this.CloseEvent();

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
        if (!this.IsOpen(trackedEvent, encounter))
        {
            this.CloseEvent();
            this.OpenNewEvent(trackedEvent, encounter);
        }
    }

    public bool IsOpenEvent(int eventId) => this.OpenEvent != null && this.OpenEventId == eventId;

    public void MoveOpenEvent(int encounterId)
    {
        this.LastClosed = null;
        if (this.OpenEventId != 0)
        {
            this.OpenEventEncounterId = encounterId;
        }
    }

    public TrackingSettings? RaidSettingsFor(PlayerData player) =>
        this.OpenRaidSettings is { } settings && this.OpenEvent is { } openEvent && openEvent.IsPresent(player) ? settings : null;

    public void RecordEvent(List<PlayerData> objectPlayers, FieldOpFrame? frame, uint yourJobId, uint[] yourStatusIds, HashSet<ulong> partyIds)
    {
        if (this.OpenEventId == 0 || frame == null)
        {
            return;
        }

        this.RecordYourJob(yourJobId);
        this.RecordPresence(objectPlayers, frame);
        this.RecordPartyMembers(partyIds);
        if (this.OpenEvent?.Type == EncounterEventType.FieldOpRaid)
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
        this.OpenEvent?.Type == trackedEvent?.Type &&
        this.OpenEvent?.GameId == trackedEvent?.GameId &&
        this.OpenEventEncounterId == (encounter?.Id ?? 0);

    private void OpenNewEvent(FieldOpEvent? trackedEvent, Encounter? encounter)
    {
        if (trackedEvent is not { } fieldOpEvent || encounter == null)
        {
            return;
        }

        this.OpenEvent = fieldOpEvent;
        this.OpenEventEncounterId = encounter.Id;
        this.RecordsDeaths = encounter.RecordsDeaths;
        this.OpenRaidSettings = fieldOpEvent.Type == EncounterEventType.FieldOpRaid ? DutySettings.ForRaid(fieldOpEvent.GameId) : null;
        var resumedEventId = this.ResumeEvent(encounter, fieldOpEvent);
        this.OpenEventId = resumedEventId ?? RepositoryContext.EncounterEventRepository.CreateEvent(encounter.Id, fieldOpEvent.Type, fieldOpEvent.GameId, Now(), this.StartingDeaths);
        if (this.IsInBaldesionArsenal)
        {
            this.Soup.Start(encounter, resumedEventId != null);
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

        if (!wasResumed && !this.IsRejoin(last, encounter))
        {
            return null;
        }

        RepositoryContext.EncounterEventRepository.ReopenEvent(last.Id);
        this.YourJobIds.AddRange(last.YourJobIds);
        this.YourJobPairs.AddRange(last.YourJobPairs);
        this.RecordedPlayerIds.UnionWith(FieldOpEvents.Players(last.Id).Select(player => player.PlayerId));
        Plugin.PluginLog.Information($"[Tracking] Reopened event {last.Id} in encounter {encounter.Id}.");
        return last.Id;
    }

    private bool IsRejoin(EncounterEvent last, Encounter encounter) =>
        last.Type != EncounterEventType.DeepDungeonSet && !last.Cleared &&
        this.LastClosed is { } closed && closed.EventId == last.Id && closed.EncounterId == encounter.Id &&
        Now() - closed.Ended <= RejoinWindowMilliseconds;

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
        if (this.OpenEventId == 0 || this.OpenEvent?.Type is not (EncounterEventType.FieldOpRaid or EncounterEventType.NotoriousMonster))
        {
            return;
        }

        var npcs = Plugin.ObjectTable.OfType<IBattleNpc>().ToList();
        this.WatchBossDeaths(npcs);
        if (this.IsInBaldesionArsenal)
        {
            this.Soup.Watch(npcs);
        }
    }

    private void WatchBossDeaths(List<IBattleNpc> npcs)
    {
        if (this.OpenEventCleared || this.OpenEvent is not { } openEvent || BossNameIds(openEvent) is not { Length: > 0 } bossNameIds)
        {
            return;
        }

        var bosses = npcs.Where(npc => bossNameIds.Contains(npc.NameId)).ToList();
        this.BossesSeenAlive.UnionWith(bosses.Where(boss => boss.CurrentHp > 0).Select(boss => boss.NameId));
        if (bosses.Count > 0 && this.BossesSeenAlive.Count == bossNameIds.Length && bosses.All(boss => boss.CurrentHp == 0))
        {
            this.MarkOpenEventCleared();
        }
    }

    private static uint[]? BossNameIds(FieldOpEvent fieldOpEvent) => fieldOpEvent.Type == EncounterEventType.NotoriousMonster
        ? NotoriousMonsters.NameIds(fieldOpEvent.GameId)
        : FieldOpRaids.FinalBossNameId(fieldOpEvent.GameId) is { } bossNameId ? [bossNameId] : null;

    public void MarkOpenRaidCleared()
    {
        if (this.OpenEventCleared || this.OpenEvent is not { Type: EncounterEventType.FieldOpRaid } raid || !FieldOpRaids.HasClearSignal(raid.GameId))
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

    private void RecordYourJob(uint jobId)
    {
        if (jobId == 0 || this.YourJobIds.Contains(jobId))
        {
            return;
        }

        this.YourJobIds.Add(jobId);
        RepositoryContext.EncounterEventRepository.SetYourJobs(this.OpenEventId, this.YourJobIds);
    }

    public void RecordDeath(int playerId)
    {
        if (this.OpenEventId != 0 && this.RecordsDeaths && this.RecordedPlayerIds.Contains(playerId))
        {
            RepositoryContext.EncounterEventRepository.AddDeath(this.OpenEventId, playerId);
        }
    }

    public void RecordJob(int playerId, uint jobId)
    {
        if (this.OpenEventId != 0 && this.RecordedPlayerIds.Contains(playerId))
        {
            RepositoryContext.EncounterEventRepository.AddJob(this.OpenEventId, playerId, jobId);
            if (this.OpenEvent?.Type != EncounterEventType.FieldOpRaid && ServiceContext.PlayerCacheService.GetPlayer(playerId) is { } player)
            {
                this.TallyVisitJobs([(player, jobId)]);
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

    private void RecordPresence(List<PlayerData> objectPlayers, FieldOpFrame frame)
    {
        if (this.OpenRaidSettings is { AddPlayers: false })
        {
            return;
        }

        var present = this.PresentAtOpenEvent(objectPlayers, frame).DistinctBy(player => player.ContentId).ToList();
        var jobsByContentId = present.ToDictionary(player => player.ContentId, player => player.ClassJob);
        var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
        var newPlayers = currentPlayers
            .Where(player => player.Id > 0 && jobsByContentId.ContainsKey(player.ContentId) && this.RecordedPlayerIds.Add(player.Id))
            .ToList();

        RepositoryContext.EncounterEventRepository.AddPlayers(this.OpenEventId, newPlayers.Select(player => (player.Id, jobsByContentId[player.ContentId])), this.StartingDeaths);
        if (this.OpenEvent?.Type == EncounterEventType.FieldOpRaid)
        {
            TallyRaidJobs(newPlayers, jobsByContentId);
        }
        else
        {
            this.TallyVisitJobs(newPlayers.Select(player => (player, jobsByContentId[player.ContentId])));
        }

        if (this.IsInBaldesionArsenal)
        {
            this.Soup.MarkLateArrivals(newPlayers);
        }

        this.RecordJobPairs(present, currentPlayers);
    }

    private void RecordPartyMembers(HashSet<ulong> partyIds)
    {
        foreach (var player in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(player => partyIds.Contains(player.ContentId) && this.RecordedPlayerIds.Contains(player.Id)))
        {
            if (this.PartiedPlayerIds.Add(player.Id))
            {
                RepositoryContext.EncounterEventRepository.SetInParty(this.OpenEventId, player.Id);
            }
        }
    }

    private void RecordJobPairs(List<PlayerData> present, List<Player> currentPlayers)
    {
        var playerIdsByContentId = currentPlayers.Where(player => this.RecordedPlayerIds.Contains(player.Id)).DistinctBy(player => player.ContentId).ToDictionary(player => player.ContentId, player => player.Id);
        foreach (var objectPlayer in present)
        {
            if (PhantomJobs.Of(objectPlayer.StatusIds) is not { } phantomJobId || !playerIdsByContentId.TryGetValue(objectPlayer.ContentId, out var playerId))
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
        foreach (var (player, jobId) in joined)
        {
            if (!this.VisitJobsTallied.Add((this.OpenEventEncounterId, player.Id, JobRoleData.ResolveJob(jobId))))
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
        var openEvent = this.OpenEvent!.Value;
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
