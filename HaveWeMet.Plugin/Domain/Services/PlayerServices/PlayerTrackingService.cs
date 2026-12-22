using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using System;
using System.Collections;
using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerTrackingService
{
    #region Fields

    private const int UnloadWaitMs = 3000;
    private volatile bool IsProcessing;
    private volatile bool IsStopping;
    private readonly ReaderWriterLockSlim Locker = new ();
    private readonly HashSet<ulong> DeadContentIds = [];
    private readonly HashSet<ulong> OutOfSightContentIds = [];
    private readonly Dictionary<ulong, uint> LastJobs = [];
    private readonly HashSet<(int PlayerEncounterId, JobPair Pair)> RecordedJobPairs = [];
    private readonly HashSet<int> PartiedPlayerEncounterIds = [];
    private bool WereYouDead;
    private int LastEncounterId;
    public event Action<Player, PlayerListFilter>? OnPlayerSelected;
    public event Action<Player>? OnCurrentPlayerAdded;
    public event Action<Player>? OnCurrentPlayerRemoved;

    #endregion

    #region Methods

    public void RegisterCurrentPlayer(Player arriving_player)
    {
        this.OnCurrentPlayerAdded?.Invoke(arriving_player);
    }

    public void Dispose()
    {
        Plugin.GameFramework.Update -= this.ProcessCurrentPlayers;
        this.IsStopping = true;
        SpinWait.SpinUntil(() => !this.IsProcessing, UnloadWaitMs);
        this.Locker.Dispose();
    }

    public void Start()
    {
        Plugin.GameFramework.Update += this.ProcessCurrentPlayers;
    }

    private void ProcessCurrentPlayers(IFramework framework)
    {
        if (!this.TryBeginProcessing())
        {
            return;
        }

        Plugin.GameFramework.RunOnFrameworkThread(() => this.ReadPlayersThenProcess());
    }

    private bool TryBeginProcessing()
    {
        if (this.IsStopping)
        {
            return false;
        }

        this.Locker.EnterWriteLock();
        try
        {
            if (this.IsProcessing)
            {
                return false;
            }

            this.IsProcessing = true;
            return true;
        }
        finally
        {
            this.Locker.ExitWriteLock();
        }
    }

    private void EndProcessing()
    {
        this.Locker.EnterWriteLock();
        try
        {
            this.IsProcessing = false;
        }
        finally
        {
            this.Locker.ExitWriteLock();
        }
    }

    private void ReadPlayersThenProcess()
    {
        try
        {
            if (Plugin.ConditionHandler.Any(ConditionFlag.DutyRecorderPlayback))
            {
                this.EndProcessing();
                return;
            }

            if (this.IsStopping)
            {
                this.EndProcessing();
                return;
            }

            var you = Plugin.ObjectCollection.LocalPlayer;
            var objectPlayers = Plugin.ObjectCollection.GetPlayers().ToList();
            var yourJobId = you?.ClassJob.RowId ?? 0;
            var areYouDead = you?.IsDead ?? false;
            var yourStatusIds = you?.GetStatusIds() ?? [];
            var yourPhantomJobId = PhantomJobs.Of(yourStatusIds);
            var yourContentId = you == null ? 0 : Plugin.PlayerState.ContentId;
            objectPlayers.AddRange(PartyRoster.ReadOutOfSight(objectPlayers, Plugin.PlayerState.ContentId));
            var partyIds = PartyRoster.ReadMembers(objectPlayers);
            var fieldOp = FieldOpReader.Read(you?.Position ?? default, yourStatusIds);
            var deepDungeon = DeepDungeonReader.Read(yourContentId, yourJobId);
            var partyFinder = PartyFinderParty.ReadCurrent(yourContentId, (uint)Plugin.ClientStateHandler.TerritoryType);
            var huntTrain = HuntTrainReader.Read(yourJobId);
            var fate = FateReader.Read(yourJobId);
            var visit = ZoneVisitPlaces.Read(you?.Position ?? default, ServiceContext.EncounterService.LastPlace);
            var circle = visit == null ? null : SocialCircle.Read(you);
            ServiceContext.FieldOpService.WatchBosses();
            PullTracker.Watch();
            TreasureDungeonTracker.WatchRareGuests();
            RouletteQueue.Watch();
            var emotes = EmoteWatcher.Read(you, objectPlayers, visit);
            Task.Run(() => this.ProcessPlayers(objectPlayers, new YouThisFrame(yourContentId, yourJobId, areYouDead, yourPhantomJobId, yourStatusIds), fieldOp, deepDungeon, partyFinder, partyIds, huntTrain, fate, visit, circle, emotes));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to read players from the object table.");
            this.EndProcessing();
        }
    }

    private void ProcessPlayers(List<PlayerData> object_players, YouThisFrame you, FieldOpFrame? field_op, DeepDungeonFrame? deep_dungeon, PartyFinderListing? party_finder, HashSet<ulong> party_ids, HuntFrame? hunt_train, FateFrame? fate, VisitFrame? visit, SocialCircle? circle, EmoteFrame emotes)
    {
        try
        {
            ServiceContext.EncounterService.SyncVisit(visit);
            ServiceContext.EncounterService.RecordYourCharacter(you.ContentId);
            ServiceContext.EncounterService.RecordYourJob(you.JobId);
            ServiceContext.EncounterService.RecordPartyFinder(party_finder);

            var areYouDead = you.IsDead;
            var justDied = areYouDead &&
                           !this.WereYouDead;
            this.WereYouDead = areYouDead;
            if (justDied)
            {
                ServiceContext.EncounterService.AddYourDeath();
                ServiceContext.FieldOpService.RecordYourDeath();
            }

            this.RemovePlayersFromLastEncounter();
            var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
            this.RecordDeaths(currentPlayers, object_players);
            this.RecordJobChanges(currentPlayers, object_players);
            this.RecordJobPairs(currentPlayers, object_players);

            if (you.PhantomJobId is { } phantomJobId)
            {
                var pair = new JobPair(you.JobId, phantomJobId);
                ServiceContext.EncounterService.RecordYourJobPair(pair);
                ServiceContext.FieldOpService.RecordYourJobPair(pair);
            }

            foreach (var player in currentPlayers.Where(p => p.OpenPlayerEncounterId != 0 &&
                                                             party_ids.Contains(p.ContentId)))
            {
                if (this.PartiedPlayerEncounterIds.Add(player.OpenPlayerEncounterId))
                {
                    PlayerEncounterService.SetInParty(player);
                }
            }

            this.RemovePlayersWhoLeft(currentPlayers, object_players);
            var eventFrame = field_op ?? deep_dungeon?.FloorSet;
            ServiceContext.FieldOpService.SyncEvent(eventFrame);
            this.AddNewPlayers(currentPlayers, OverworldAdmission.Admit(FieldOpService.Admit(object_players, field_op), visit, circle));
            Interactions.Save(emotes, you.ContentId, object_players);
            this.FillAppearancesOnceSeen(currentPlayers, object_players);
            ServiceContext.FieldOpService.RecordEvent(object_players, eventFrame, you.JobId, you.StatusIds, party_ids);
            ServiceContext.DeepDungeonService.Sync(deep_dungeon);
            ServiceContext.HuntTrainService.Update(hunt_train, object_players, party_ids, you.ContentId);
            ServiceContext.FateService.Update(fate, object_players, party_ids, you.ContentId);
            FieldOpVisits.MergeRequested();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed while processing current players.");
        }
        finally
        {
            this.EndProcessing();
        }
    }

    private void RecordDeaths(List<Player> current_players, List<PlayerData> object_players)
    {
        foreach (var objectPlayer in object_players)
        {
            if (!objectPlayer.IsDead)
            {
                this.DeadContentIds.Remove(objectPlayer.ContentId);
                continue;
            }

            if (!this.DeadContentIds.Add(objectPlayer.ContentId))
            {
                continue;
            }

            var currentPlayer = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            if (currentPlayer == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddDeath(currentPlayer), $"Failed to record a death for player {currentPlayer.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordDeath(currentPlayer.Id), $"Failed to record an event death for player {currentPlayer.Id}.");
        }
    }

    private void RecordJobChanges(List<Player> current_players, List<PlayerData> object_players)
    {
        foreach (var objectPlayer in object_players)
        {
            var hadJob = this.LastJobs.TryGetValue(objectPlayer.ContentId, out var lastJob);
            this.LastJobs[objectPlayer.ContentId] = objectPlayer.ClassJob;
            if (!hadJob || lastJob == objectPlayer.ClassJob)
            {
                continue;
            }

            var currentPlayer = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            if (currentPlayer == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddJob(currentPlayer, objectPlayer.ClassJob), $"Failed to record a job change for player {currentPlayer.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordJob(currentPlayer.Id, objectPlayer.ClassJob), $"Failed to record an event job change for player {currentPlayer.Id}.");
        }
    }

    private void RecordJobPairs(List<Player> current_players, List<PlayerData> object_players)
    {
        foreach (var objectPlayer in object_players)
        {
            if (PhantomJobs.Of(objectPlayer.StatusIds) is not { } phantomJobId)
            {
                continue;
            }

            var currentPlayer = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId);
            if (currentPlayer is { OpenPlayerEncounterId: not 0 } &&
                this.RecordedJobPairs.Add((currentPlayer.OpenPlayerEncounterId, pair)))
            {
                SafeAction.Run(() => PlayerEncounterService.AddJobPair(currentPlayer, pair), $"Failed to record a job pair for player {currentPlayer.Id}.");
            }
        }
    }

    private void RemovePlayersFromLastEncounter()
    {
        if (ServiceContext.EncounterService.GetCurrentEncounter() is not { } lastEncounter ||
            lastEncounter.Id == this.LastEncounterId)
        {
            return;
        }

        this.LastEncounterId = lastEncounter.Id;
        foreach (var remainingPlayer in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(p => !IsOpenIn(p, lastEncounter.Id))
                                                                                             .ToList())
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(remainingPlayer), $"Failed to remove player {remainingPlayer.Id} from the last encounter.");
        }
    }

    private static bool IsOpenIn(Player player, int encounter_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounter_id) is { } playerEncounter &&
               playerEncounter.Id == player.OpenPlayerEncounterId;
    }

    private void RemovePlayersWhoLeft(List<Player> current_players, List<PlayerData> object_players)
    {
        var playersWhoLeft = current_players
            .Where(c => object_players.All(o => o.ContentId != c.ContentId))
            .ToList();

        foreach (var playerWhoLeft in playersWhoLeft)
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(playerWhoLeft), $"Failed to remove current player {playerWhoLeft.Id}.");
        }
    }

    private void AddNewPlayers(List<Player> current_players, List<PlayerData> object_players)
    {
        var newPlayers = object_players
            .Where(o => current_players.All(c => c.ContentId != o.ContentId))
            .ToList();

        foreach (var player in newPlayers)
        {
            SafeAction.Run(() => this.AddOrUpdatePlayer(player), $"Failed to add or update player with ContentId {player.ContentId}.");
        }
    }

    public static void CreateNewPlayer(string player_name, uint world_id, ulong content_id = 0, bool is_seen = true)
    {
        var newPlayer = new Player
        {
            Key = PlayerKeyBuilder.Build(player_name, world_id),
            Name = player_name,
            WorldId = world_id,
            ContentId = content_id,
            Created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

        if (is_seen)
        {
            newPlayer.FirstSeen = newPlayer.Created;
        }

        ServiceContext.PlayerDataService.AddPlayer(newPlayer);
    }

    public void SelectPlayer(string player_name, string world_name)
    {
        var worldId = Sheets.GetWorldIdByName(world_name);
        var selectedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_name, worldId);
        if (selectedPlayer == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        this.OnPlayerSelected?.Invoke(selectedPlayer, PlayerListFilter.AllPlayers);
    }

    public void SelectPlayer(int player_id)
    {
        var selectedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (selectedPlayer == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        this.OnPlayerSelected?.Invoke(selectedPlayer, PlayerListFilter.AllPlayers);
    }

    public void AddOrUpdatePlayer(PlayerData toad_player, bool is_current = true, bool is_user_request = false, PlayerListFilter list_filter = PlayerListFilter.AllPlayers)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTrackingService.AddOrUpdatePlayer(): {toad_player.ContentId}, {toad_player.Name}, {toad_player.HomeWorld}, {is_user_request}");
        var currentEncounter = ServiceContext.EncounterService.GetCurrentEncounter();
        var knownPlayer = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld);

        if (currentEncounter == null)
        {
            HandleContentIdUpdateOnly(knownPlayer, toad_player);
            Plugin.PluginLog.Verbose("Encounter is missing.");
            return;
        }

        var raidSettings = ServiceContext.FieldOpService.RaidSettingsFor(toad_player);
        if (!(raidSettings?.AddPlayers ?? currentEncounter.SavePlayers) && !is_user_request)
        {
            HandleContentIdUpdateOnly(knownPlayer, toad_player);
            Plugin.PluginLog.Verbose("Encounter is not set to save players.");
            return;
        }

        if (PlayerEncounterService.TerritoryOf(currentEncounter) is not { } encounterTerritory)
        {
            HandleContentIdUpdateOnly(knownPlayer, toad_player);
            return;
        }

        var isSighting = is_current &&
                         !is_user_request;
        if (knownPlayer == null)
        {
            Plugin.PluginLog.Verbose("Player not found, creating new player.");
            var key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld);
            this.CreateNewPlayer(toad_player, key, isSighting, raidSettings?.DefaultGroupIds ?? currentEncounter.DefaultGroupIds, raidSettings?.DefaultGroupSource ?? currentEncounter.DefaultGroupSource, encounterTerritory);
            knownPlayer = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld);
            if (knownPlayer != null)
            {
                if (is_user_request)
                {
                    this.OnPlayerSelected?.Invoke(knownPlayer, list_filter);
                }
                else if (currentEncounter.SaveEncounter)
                {
                    knownPlayer.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toad_player, knownPlayer);
                }
            }
        }
        else if (is_user_request || !knownPlayer.IsCurrent)
        {
            Plugin.PluginLog.Verbose(is_user_request ? "Force load player, used for player search." : "Player found, updating existing player.");
            knownPlayer = this.UpdateExistingPlayer(knownPlayer, toad_player, isSighting, encounterTerritory);
            if (is_user_request)
            {
                this.OnPlayerSelected?.Invoke(knownPlayer, list_filter);
            }
            else if (currentEncounter.SaveEncounter)
            {
                knownPlayer.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toad_player, knownPlayer);
            }
        }
    }

    internal void RemoveCurrentPlayer(uint entity_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTrackingService.RemoveCurrentPlayer(): {entity_id}");
        var leavingPlayer = ServiceContext.PlayerDataService.GetPlayer(entity_id);
        if (leavingPlayer == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        if (!leavingPlayer.IsCurrent)
        {
            Plugin.PluginLog.Verbose("Player is not current.");
            return;
        }

        this.RemoveCurrentPlayer(leavingPlayer);
    }

    internal void RemoveCurrentPlayer(Player leaving_player)
    {
        PlayerEncounterService.EndPlayerEncounter(leaving_player, ServiceContext.EncounterService.GetCurrentEncounter());
        leaving_player.IsCurrent = false;
        leaving_player.LastSeen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        leaving_player.OpenPlayerEncounterId = 0;
        ServiceContext.PlayerDataService.UpdatePlayer(leaving_player);
        this.OnCurrentPlayerRemoved?.Invoke(leaving_player);
    }

    private static void HandleContentIdUpdateOnly(Player? known_player, PlayerData toad_player)
    {
        if (known_player is not { ContentId: 0 })
        {
            return;
        }

        known_player.ContentId = toad_player.ContentId;
        Plugin.PluginLog.Verbose($"Player content id updated: {known_player.Name}@{known_player.WorldId}");
        ServiceContext.PlayerDataService.UpdatePlayer(known_player);
    }

    private static bool IsZoneVisit()
    {
        return ServiceContext.EncounterService.GetCurrentEncounter()?.IsZoneVisit == true;
    }

    private void CreateNewPlayer(PlayerData toad_player, string key, bool is_current, IReadOnlyCollection<int> default_group_ids, GroupSource default_group_source, Territory encounter_territory)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var newPlayer = new Player
        {
            Key = key,
            EntityId = toad_player.EntityId,
            ContentId = toad_player.ContentId,
            Name = toad_player.Name,
            WorldId = toad_player.HomeWorld,
            FreeCompany = FreeCompanyMembership.CheckFreeCompany(toad_player.CompanyTag, encounter_territory.InContent() ||
                                                                                         toad_player.IsOutOfSight),
            Customize = toad_player.Customize,
            LastTerritoryType = (ushort)(is_current ? encounter_territory.TerritoryId : 0),
            Created = currentTime,
            FirstSeen = is_current ? currentTime : 0,
            IsCurrent = is_current,
            LastSeen = is_current ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : 0,
            SeenCount = is_current &&
                        !IsZoneVisit() ? 1 : 0,
            OverworldSeenCount = is_current &&
                                 IsZoneVisit() ? 1 : 0,
        };

        ServiceContext.PlayerDataService.AddPlayer(newPlayer);
        PlayerGroupService.AssignGroupsToPlayer(newPlayer.Id, default_group_ids, default_group_source);
        this.OnCurrentPlayerAdded?.Invoke(newPlayer);
    }

    private static void ApplyAppearance(Player changed_player, PlayerData toad_player, Territory encounter_territory)
    {
        if (changed_player.Customize != null &&
            !StructuralComparisons.StructuralEqualityComparer.Equals(changed_player.Customize, toad_player.Customize))
        {
            PlayerHistoryService.AddCustomizeHistory(changed_player.Id, changed_player.Customize);
        }

        changed_player.Customize = toad_player.Customize;
        changed_player.FreeCompany = FreeCompanyMembership.CheckFreeCompany(toad_player.CompanyTag, changed_player.FreeCompany, encounter_territory.InContent());
    }

    private void FillAppearancesOnceSeen(List<Player> current_players, List<PlayerData> players)
    {
        if (PlayerEncounterService.FindEncounterTerritory() is not { } encounterTerritory)
        {
            return;
        }

        foreach (var seen in players.Where(p => !p.IsOutOfSight &&
                                                this.OutOfSightContentIds.Remove(p.ContentId)))
        {
            var currentPlayer = current_players.FirstOrDefault(c => c.ContentId == seen.ContentId);
            if (currentPlayer == null)
            {
                continue;
            }

            ApplyAppearance(currentPlayer, seen, encounterTerritory);
            SafeAction.Run(() => ServiceContext.PlayerDataService.UpdatePlayer(currentPlayer), $"Failed to fill in the appearance of player {currentPlayer.Id}.");
        }

        this.OutOfSightContentIds.UnionWith(players.Where(p => p.IsOutOfSight)
                                                   .Select(p => p.ContentId));
    }

    private Player UpdateExistingPlayer(Player existing_player, PlayerData toad_player, bool is_current, Territory encounter_territory)
    {
        if (is_current)
        {
            if (existing_player.Name != toad_player.Name || existing_player.WorldId != toad_player.HomeWorld)
            {
                PlayerHistoryService.AddNameWorldHistory(existing_player.Id, existing_player.Name, existing_player.WorldId);
            }

            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            existing_player.Key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld);
            existing_player.Name = toad_player.Name;
            existing_player.WorldId = toad_player.HomeWorld;
            if (!toad_player.IsOutOfSight)
            {
                ApplyAppearance(existing_player, toad_player, encounter_territory);
            }

            existing_player.EntityId = toad_player.EntityId;
            existing_player.ContentId = toad_player.ContentId;
            if (!PlayerEncounterService.AlreadyMetThisEncounter(existing_player) && !(IsZoneVisit() && Interactions.IsOpenWith(existing_player)))
            {
                if (IsZoneVisit())
                {
                    existing_player.OverworldSeenCount += 1;
                }
                else
                {
                    existing_player.SeenCount += 1;
                }
            }

            existing_player.LastTerritoryType = encounter_territory.TerritoryId;
            existing_player.LastSeen = currentTime;
            existing_player.IsCurrent = true;
            if (existing_player.FirstSeen == 0)
            {
                existing_player.FirstSeen = currentTime;
            }

            ServiceContext.PlayerDataService.UpdatePlayer(existing_player);
        }

        existing_player = ServiceContext.PlayerDataService.GetPlayer(existing_player.Id) ?? existing_player;
        this.OnCurrentPlayerAdded?.Invoke(existing_player);
        return existing_player;
    }

    #endregion

    #region Nested Classes

    private readonly record struct YouThisFrame(ulong ContentId, uint JobId, bool IsDead, uint? PhantomJobId, uint[] StatusIds);

    #endregion
}
