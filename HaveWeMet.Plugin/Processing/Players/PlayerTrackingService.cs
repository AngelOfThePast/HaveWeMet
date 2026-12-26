using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerTrackingService
{
    #region Properties

    private TrackingFrameWatcher FrameWatcher { get; } = new();
    private HashSet<ulong> DeadContentIds { get; } = [];
    private HashSet<ulong> OutOfSightContentIds { get; } = [];
    private Dictionary<ulong, uint> LastJobs { get; } = [];
    private HashSet<(int PlayerEncounterId, JobPair Pair)> RecordedJobPairs { get; } = [];
    private HashSet<int> PartiedPlayerEncounterIds { get; } = [];
    private HashSet<int> CountedPlayerIds { get; } = [];
    private bool WereYouDead { get; set; }
    private int LastEncounterId { get; set; }

    #endregion

    #region Events

    public event Action<Player, PlayerListFilter>? PlayerSelected;
    public event Action<Player>? CurrentPlayerAdded;

    #endregion

    #region Start and Stop

    public void Start()
    {
        this.FrameWatcher.FrameRead += this.ProcessPlayers;
        this.FrameWatcher.Start();
    }

    public void Dispose() => this.FrameWatcher.Dispose();

    #endregion

    #region Add

    private void AddNewPlayers(List<Player> current_players, List<PlayerData> admitted_players)
    {
        foreach (var newPlayer in admitted_players.Where(p => FindCurrent(current_players, p) == null))
        {
            SafeAction.Run(() => this.AddOrUpdatePlayer(newPlayer), $"Failed to add or update player with ContentId {newPlayer.ContentId}.");
        }
    }

    public void AddOrUpdatePlayer(PlayerData toad_player, bool is_current = true, bool is_user_request = false, PlayerListFilter list_filter = PlayerListFilter.AllPlayers)
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        var knownPlayer = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld);
        var raidSettings = currentEncounter == null ? null : ServiceContext.FieldOpService.RaidSettingsFor(toad_player);
        var savesPlayer = is_user_request || (raidSettings?.AddPlayers ?? currentEncounter?.SavePlayers) == true;
        var encounterTerritory = currentEncounter == null || !savesPlayer ? null : PlayerEncounterService.TerritoryOf(currentEncounter);
        if (currentEncounter == null || encounterTerritory == null)
        {
            Plugin.PluginLog.Verbose("There is no encounter that saves this player.");
            FillContentId(knownPlayer, toad_player);
            return;
        }

        if (knownPlayer?.IsCurrent == true && !is_user_request)
        {
            return;
        }

        var isSighting = is_current && !is_user_request;
        if (knownPlayer == null)
        {
            this.CreateNewPlayer(toad_player, isSighting, encounterTerritory, raidSettings?.DefaultGroupIds ?? currentEncounter.DefaultGroupIds, raidSettings?.DefaultGroupSource ?? currentEncounter.DefaultGroupSource);
        }
        else
        {
            this.UpdateExistingPlayer(knownPlayer, toad_player, isSighting, encounterTerritory);
        }

        var trackedPlayer = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld) ?? knownPlayer;
        if (trackedPlayer != null && is_user_request)
        {
            this.PlayerSelected?.Invoke(trackedPlayer, list_filter);
        }
        else if (trackedPlayer != null && currentEncounter.SaveEncounter)
        {
            trackedPlayer.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toad_player, trackedPlayer);
        }
    }

    private static void FillContentId(Player? known_player, PlayerData toad_player)
    {
        if (known_player?.ContentId == 0)
        {
            known_player.ContentId = toad_player.ContentId;
            Plugin.PluginLog.Verbose($"Player content id updated: {known_player.Name}@{known_player.WorldId}");
            ServiceContext.PlayerDataService.UpdatePlayer(known_player);
        }
    }

    private void CreateNewPlayer(PlayerData toad_player, bool is_current, Territory encounter_territory, IReadOnlyCollection<int> default_group_ids, GroupSource default_group_source)
    {
        var currentTime = Clock.Now;
        var newPlayer = new Player
        {
            Key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld),
            EntityId = toad_player.EntityId,
            ContentId = toad_player.ContentId,
            Name = toad_player.Name,
            WorldId = toad_player.HomeWorld,
            FreeCompany = FreeCompanyMembership.CheckFreeCompany(toad_player.CompanyTag, encounter_territory.InContent() || toad_player.IsOutOfSight),
            Customize = toad_player.Customize,
            LastTerritoryType = (ushort)(is_current ? encounter_territory.TerritoryId : 0),
            Created = currentTime,
            FirstSeen = is_current ? currentTime : 0,
            LastSeen = is_current ? currentTime : 0,
            IsCurrent = is_current,
        };
        ServiceContext.PlayerDataService.AddPlayer(newPlayer);
        if (is_current)
        {
            CountMeeting(newPlayer);
            this.CountedPlayerIds.Add(newPlayer.Id);
        }

        PlayerGroupService.AssignGroupsToPlayer(newPlayer.Id, default_group_ids, default_group_source);
        this.CurrentPlayerAdded?.Invoke(newPlayer);
    }

    public static void CreateNewPlayer(string player_name, uint world_id, ulong content_id = 0, bool is_seen = true)
    {
        var currentTime = Clock.Now;
        ServiceContext.PlayerDataService.AddPlayer(new Player
        {
            Key = PlayerKeyBuilder.Build(player_name, world_id),
            Name = player_name,
            WorldId = world_id,
            ContentId = content_id,
            Created = currentTime,
            FirstSeen = is_seen ? currentTime : 0,
        });
    }

    #endregion

    #region Update

    private void ProcessPlayers(TrackingFrame frame)
    {
        ServiceContext.EncounterService.SyncVisit(frame.Visit);
        this.RecordYou(frame);
        this.RemovePlayersFromLastEncounter();
        var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
        this.RecordDeaths(currentPlayers, frame.Players);
        this.RecordJobChanges(currentPlayers, frame.Players);
        this.RecordJobPairs(currentPlayers, frame.Players);
        this.RecordPartyMembers(currentPlayers, frame.PartyIds);
        this.RemovePlayersWhoLeft(currentPlayers, frame.Players);
        var eventFrame = frame.FieldOp ?? frame.DeepDungeon?.FloorSet;
        ServiceContext.FieldOpService.SyncEvent(eventFrame);
        this.AddNewPlayers(currentPlayers, OverworldAdmission.Admit(FieldOpService.Admit(frame.Players, frame.FieldOp), frame.Visit, frame.Circle));
        Interactions.Save(frame.Emotes, frame.You.ContentId, frame.Players);
        this.FillAppearancesOnceSeen(currentPlayers, frame.Players);
        ServiceContext.FieldOpService.RecordEvent(frame.Players, eventFrame, frame.You.JobId, frame.You.StatusIds, frame.PartyIds);
        ServiceContext.DeepDungeonService.Sync(frame.DeepDungeon);
        ServiceContext.HuntTrainService.Update(frame.Hunt, frame.Players, frame.PartyIds, frame.You.ContentId);
        ServiceContext.FateService.Update(frame.Fate, frame.Players, frame.PartyIds, frame.You.ContentId);
        FieldOpVisits.MergeRequested();
    }

    private void RecordYou(TrackingFrame frame)
    {
        ServiceContext.EncounterService.RecordYourCharacter(frame.You.ContentId);
        ServiceContext.EncounterService.RecordYourJob(frame.You.JobId);
        ServiceContext.EncounterService.RecordPartyFinder(frame.PartyFinder);
        if (frame.You.IsDead && !this.WereYouDead)
        {
            ServiceContext.EncounterService.AddYourDeath();
            ServiceContext.FieldOpService.RecordYourDeath();
        }

        this.WereYouDead = frame.You.IsDead;
        if (frame.You.PhantomJobId != null)
        {
            var pair = new JobPair(frame.You.JobId, frame.You.PhantomJobId.Value);
            ServiceContext.EncounterService.RecordYourJobPair(pair);
            ServiceContext.FieldOpService.RecordYourJobPair(pair);
        }
    }

    private void RecordDeaths(List<Player> current_players, List<PlayerData> seen_players)
    {
        this.DeadContentIds.ExceptWith(seen_players.Where(p => !p.IsDead).Select(p => p.ContentId));
        foreach (var deadPlayer in seen_players.Where(p => p.IsDead && this.DeadContentIds.Add(p.ContentId)))
        {
            var currentPlayer = FindCurrent(current_players, deadPlayer);
            if (currentPlayer != null)
            {
                SafeAction.Run(() => PlayerEncounterService.AddDeath(currentPlayer), $"Failed to record a death for player {currentPlayer.Id}.");
                SafeAction.Run(() => ServiceContext.FieldOpService.RecordDeath(currentPlayer.Id), $"Failed to record an event death for player {currentPlayer.Id}.");
            }
        }
    }

    private void RecordJobChanges(List<Player> current_players, List<PlayerData> seen_players)
    {
        foreach (var seenPlayer in seen_players)
        {
            var hasChangedJob = this.LastJobs.TryGetValue(seenPlayer.ContentId, out var lastJobId) && lastJobId != seenPlayer.ClassJob;
            this.LastJobs[seenPlayer.ContentId] = seenPlayer.ClassJob;
            var currentPlayer = hasChangedJob ? FindCurrent(current_players, seenPlayer) : null;
            if (currentPlayer != null)
            {
                SafeAction.Run(() => PlayerEncounterService.AddJob(currentPlayer, seenPlayer.ClassJob), $"Failed to record a job change for player {currentPlayer.Id}.");
                SafeAction.Run(() => ServiceContext.FieldOpService.RecordJob(currentPlayer.Id, seenPlayer.ClassJob), $"Failed to record an event job change for player {currentPlayer.Id}.");
            }
        }
    }

    private void RecordJobPairs(List<Player> current_players, List<PlayerData> seen_players)
    {
        foreach (var seenPlayer in seen_players)
        {
            var phantomJobId = PhantomJobs.Of(seenPlayer.StatusIds);
            var pair = new JobPair(seenPlayer.ClassJob, phantomJobId ?? 0);
            var currentPlayer = phantomJobId == null ? null : FindCurrent(current_players, seenPlayer);
            if (currentPlayer != null && currentPlayer.OpenPlayerEncounterId != 0 && this.RecordedJobPairs.Add((currentPlayer.OpenPlayerEncounterId, pair)))
            {
                SafeAction.Run(() => PlayerEncounterService.AddJobPair(currentPlayer, pair), $"Failed to record a job pair for player {currentPlayer.Id}.");
            }
        }
    }

    private void RecordPartyMembers(List<Player> current_players, HashSet<ulong> party_ids)
    {
        var partyMembers = current_players.Where(p => p.OpenPlayerEncounterId != 0 && party_ids.Contains(p.ContentId));
        foreach (var newPartyMember in partyMembers.Where(p => this.PartiedPlayerEncounterIds.Add(p.OpenPlayerEncounterId)))
        {
            PlayerEncounterService.SetInParty(newPartyMember);
        }
    }

    private void FillAppearancesOnceSeen(List<Player> current_players, List<PlayerData> seen_players)
    {
        var encounterTerritory = PlayerEncounterService.FindEncounterTerritory();
        if (encounterTerritory == null)
        {
            return;
        }

        foreach (var seenPlayer in seen_players.Where(p => !p.IsOutOfSight && this.OutOfSightContentIds.Remove(p.ContentId)))
        {
            var currentPlayer = FindCurrent(current_players, seenPlayer);
            if (currentPlayer != null)
            {
                ApplyAppearance(currentPlayer, seenPlayer, encounterTerritory);
                SafeAction.Run(() => ServiceContext.PlayerDataService.UpdatePlayer(currentPlayer), $"Failed to fill in the appearance of player {currentPlayer.Id}.");
            }
        }

        this.OutOfSightContentIds.UnionWith(seen_players.Where(p => p.IsOutOfSight).Select(p => p.ContentId));
    }

    private void RemovePlayersFromLastEncounter()
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (currentEncounter == null || currentEncounter.Id == this.LastEncounterId)
        {
            return;
        }

        this.LastEncounterId = currentEncounter.Id;
        this.CountedPlayerIds.Clear();
        foreach (var remainingPlayer in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(p => !IsOpenIn(p, currentEncounter.Id)))
        {
            SafeAction.Run(() => RemoveCurrentPlayer(remainingPlayer), $"Failed to remove player {remainingPlayer.Id} from the last encounter.");
        }
    }

    private static bool IsOpenIn(Player player, int encounter_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounter_id)?.Id == player.OpenPlayerEncounterId;
    }

    private void RemovePlayersWhoLeft(List<Player> current_players, List<PlayerData> seen_players)
    {
        foreach (var playerWhoLeft in current_players.Where(c => seen_players.All(s => s.ContentId != c.ContentId)))
        {
            SafeAction.Run(() => RemoveCurrentPlayer(playerWhoLeft), $"Failed to remove current player {playerWhoLeft.Id}.");
        }
    }

    private static void RemoveCurrentPlayer(Player leaving_player)
    {
        PlayerEncounterService.EndPlayerEncounter(leaving_player, ServiceContext.EncounterService.CurrentEncounter);
        leaving_player.IsCurrent = false;
        leaving_player.LastSeen = Clock.Now;
        leaving_player.OpenPlayerEncounterId = 0;
        ServiceContext.PlayerDataService.UpdatePlayer(leaving_player);
    }

    private void UpdateExistingPlayer(Player existing_player, PlayerData toad_player, bool is_current, Territory encounter_territory)
    {
        if (is_current)
        {
            this.ApplySighting(existing_player, toad_player, encounter_territory);
            ServiceContext.PlayerDataService.UpdatePlayer(existing_player);
        }

        this.CurrentPlayerAdded?.Invoke(ServiceContext.PlayerDataService.GetPlayer(existing_player.Id) ?? existing_player);
    }

    private void ApplySighting(Player existing_player, PlayerData toad_player, Territory encounter_territory)
    {
        if (existing_player.Name != toad_player.Name || existing_player.WorldId != toad_player.HomeWorld)
        {
            PlayerHistoryService.AddNameWorldHistory(existing_player.Id, existing_player.Name, existing_player.WorldId);
        }

        existing_player.Key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld);
        existing_player.Name = toad_player.Name;
        existing_player.WorldId = toad_player.HomeWorld;
        existing_player.EntityId = toad_player.EntityId;
        existing_player.ContentId = toad_player.ContentId;
        if (!toad_player.IsOutOfSight)
        {
            ApplyAppearance(existing_player, toad_player, encounter_territory);
        }

        var isCounted = !this.CountedPlayerIds.Add(existing_player.Id) || PlayerEncounterService.AlreadyMetThisEncounter(existing_player);
        if (!isCounted && !(IsZoneVisit() && Interactions.IsOpenWith(existing_player)))
        {
            CountMeeting(existing_player);
        }

        var currentTime = Clock.Now;
        existing_player.LastTerritoryType = encounter_territory.TerritoryId;
        existing_player.FirstSeen = existing_player.FirstSeen == 0 ? currentTime : existing_player.FirstSeen;
        existing_player.LastSeen = currentTime;
        existing_player.IsCurrent = true;
    }

    #endregion

    #region Helpers

    private static Player? FindCurrent(List<Player> current_players, PlayerData seen_player)
    {
        return current_players.FirstOrDefault(c => c.ContentId == seen_player.ContentId);
    }

    private static void CountMeeting(Player met_player)
    {
        if (IsZoneVisit())
        {
            PlayerDataService.CountPasses(met_player, 1);
        }
        else
        {
            PlayerDataService.CountMeeting(met_player);
        }
    }

    private static bool IsZoneVisit() => ServiceContext.EncounterService.CurrentEncounter?.IsZoneVisit == true;

    private static void ApplyAppearance(Player changed_player, PlayerData toad_player, Territory encounter_territory)
    {
        if (changed_player.Customize != null && !StructuralComparisons.StructuralEqualityComparer.Equals(changed_player.Customize, toad_player.Customize))
        {
            PlayerHistoryService.AddCustomizeHistory(changed_player.Id, changed_player.Customize);
        }

        changed_player.Customize = toad_player.Customize;
        changed_player.FreeCompany = FreeCompanyMembership.CheckFreeCompany(toad_player.CompanyTag, changed_player.FreeCompany, encounter_territory.InContent());
    }

    #endregion
}
