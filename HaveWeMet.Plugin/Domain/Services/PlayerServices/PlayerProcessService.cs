using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using System;
using System.Collections;
using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerProcessService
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

    public void RegisterCurrentPlayer(Player player)
    {
        this.OnCurrentPlayerAdded?.Invoke(player);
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
            this.RecordYourDeath(you.IsDead);
            this.RemovePlayersFromLastEncounter();
            var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
            this.RecordDeaths(currentPlayers, object_players);
            this.RecordJobChanges(currentPlayers, object_players);
            this.RecordJobPairs(currentPlayers, object_players);
            RecordYourJobPair(you);
            this.RecordPartyMembers(currentPlayers, party_ids);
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

    private void RecordYourDeath(bool are_you_dead)
    {
        var justDied = are_you_dead &&
                       !this.WereYouDead;
        this.WereYouDead = are_you_dead;
        if (!justDied)
        {
            return;
        }

        ServiceContext.EncounterService.AddYourDeath();
        ServiceContext.FieldOpService.RecordYourDeath();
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

            var player = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            if (player == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddDeath(player), $"Failed to record a death for player {player.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordDeath(player.Id), $"Failed to record an event death for player {player.Id}.");
        }
    }

    private void RecordJobChanges(List<Player> current_players, List<PlayerData> object_players)
    {
        foreach (var objectPlayer in object_players)
        {
            var hadJob = this.LastJobs.TryGetValue(objectPlayer.ContentId, out var lastJob);
            this.LastJobs[objectPlayer.ContentId] = objectPlayer.ClassJob;
            if (!hadJob ||
                lastJob == objectPlayer.ClassJob)
            {
                continue;
            }

            var player = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            if (player == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddJob(player, objectPlayer.ClassJob), $"Failed to record a job change for player {player.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordJob(player.Id, objectPlayer.ClassJob), $"Failed to record an event job change for player {player.Id}.");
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

            var player = current_players.FirstOrDefault(c => c.ContentId == objectPlayer.ContentId);
            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId);
            if (player is { OpenPlayerEncounterId: not 0 } &&
                this.RecordedJobPairs.Add((player.OpenPlayerEncounterId, pair)))
            {
                SafeAction.Run(() => PlayerEncounterService.AddJobPair(player, pair), $"Failed to record a job pair for player {player.Id}.");
            }
        }
    }

    private void RecordPartyMembers(List<Player> current_players, HashSet<ulong> party_ids)
    {
        foreach (var player in current_players.Where(p => p.OpenPlayerEncounterId != 0 &&
                                                          party_ids.Contains(p.ContentId)))
        {
            if (this.PartiedPlayerEncounterIds.Add(player.OpenPlayerEncounterId))
            {
                PlayerEncounterService.SetInParty(player);
            }
        }
    }

    private static void RecordYourJobPair(YouThisFrame you)
    {
        if (you.PhantomJobId is not { } phantomJobId)
        {
            return;
        }

        var pair = new JobPair(you.JobId, phantomJobId);
        ServiceContext.EncounterService.RecordYourJobPair(pair);
        ServiceContext.FieldOpService.RecordYourJobPair(pair);
    }

    private void RemovePlayersFromLastEncounter()
    {
        if (ServiceContext.EncounterService.GetCurrentEncounter() is not { } encounter ||
            encounter.Id == this.LastEncounterId)
        {
            return;
        }

        this.LastEncounterId = encounter.Id;
        foreach (var player in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(p => !IsOpenIn(p, encounter.Id))
                                                                                    .ToList())
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(player), $"Failed to remove player {player.Id} from the last encounter.");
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

        foreach (var player in playersWhoLeft)
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(player), $"Failed to remove current player {player.Id}.");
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

    public static void CreateNewPlayer(string name, uint world_id, ulong content_id = 0, bool is_seen = true)
    {
        var key = PlayerKeyBuilder.Build(name, world_id);
        var player = new Player
        {
            Key = key,
            Name = name,
            WorldId = world_id,
            ContentId = content_id,
            Created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

        if (is_seen)
        {
            player.FirstSeen = player.Created;
        }

        ServiceContext.PlayerDataService.AddPlayer(player);
    }

    public void SelectPlayer(string name, string world_name)
    {
        var worldId = Sheets.GetWorldIdByName(world_name);
        var player = ServiceContext.PlayerDataService.GetPlayer(name, worldId);
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        this.OnPlayerSelected?.Invoke(player, PlayerListFilter.AllPlayers);
    }

    public void SelectPlayer(int player_id)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }
        this.OnPlayerSelected?.Invoke(player, PlayerListFilter.AllPlayers);
    }

    public void AddOrUpdatePlayer(PlayerData toad_player, bool is_current = true, bool is_user_request = false, PlayerListFilter list_filter = PlayerListFilter.AllPlayers)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerProcessService.AddOrUpdatePlayer(): {toad_player.ContentId}, {toad_player.Name}, {toad_player.HomeWorld}, {is_user_request}");
        var enc = ServiceContext.EncounterService.GetCurrentEncounter();
        var player = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld);

        if (enc == null)
        {
            HandleContentIdUpdateOnly(player, toad_player);
            Plugin.PluginLog.Verbose("Encounter is missing.");
            return;
        }

        var raidSettings = ServiceContext.FieldOpService.RaidSettingsFor(toad_player);
        if (!(raidSettings?.AddPlayers ?? enc.SavePlayers) &&
            !is_user_request)
        {
            HandleContentIdUpdateOnly(player, toad_player);
            Plugin.PluginLog.Verbose("Encounter is not set to save players.");
            return;
        }

        if (PlayerEncounterService.LocationOf(enc) is not { } loc)
        {
            HandleContentIdUpdateOnly(player, toad_player);
            return;
        }

        var isSighting = is_current &&
                         !is_user_request;
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found, creating new player.");
            var key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld);
            this.CreateNewPlayer(toad_player, key, isSighting, raidSettings?.DefaultGroupIds ?? enc.DefaultCategoryIds, raidSettings?.DefaultGroupSource ?? enc.DefaultGroupSource, loc);
            player = ServiceContext.PlayerDataService.GetPlayer(toad_player.ContentId, toad_player.Name, toad_player.HomeWorld);
            if (player != null)
            {
                if (is_user_request)
                {
                    this.OnPlayerSelected?.Invoke(player, list_filter);
                }
                else if (enc.SaveEncounter)
                {
                    player.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toad_player, player);
                }
            }
        }
        else if (is_user_request)
        {
            Plugin.PluginLog.Verbose("Force load player, used for player search.");
            player = this.UpdateExistingPlayer(player, toad_player, isSighting, loc);
            this.OnPlayerSelected?.Invoke(player, list_filter);
        }
        else if (!player.IsCurrent)
        {
            Plugin.PluginLog.Verbose("Player found, updating existing player.");
            player = this.UpdateExistingPlayer(player, toad_player, is_current, loc);
            ServiceContext.PlayerAlertService.SendProximityAlert(player);
            if (enc.SaveEncounter)
            {
                player.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toad_player, player);
            }
        }
    }

    internal void RemoveCurrentPlayer(uint entity_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerProcessService.RemoveCurrentPlayer(): {entity_id}");
        var player = ServiceContext.PlayerDataService.GetPlayer(entity_id);
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        if (!player.IsCurrent)
        {
            Plugin.PluginLog.Verbose("Player is not current.");
            return;
        }

        this.RemoveCurrentPlayer(player);
    }

    internal void RemoveCurrentPlayer(Player player)
    {
        PlayerEncounterService.EndPlayerEncounter(player, ServiceContext.EncounterService.GetCurrentEncounter());
        player.IsCurrent = false;
        player.LastSeen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        player.OpenPlayerEncounterId = 0;
        ServiceContext.PlayerDataService.UpdatePlayer(player);
        this.OnCurrentPlayerRemoved?.Invoke(player);
    }

    private static void HandleContentIdUpdateOnly(Player? player, PlayerData toad_player)
    {
        if (player is not { ContentId: 0 })
        {
            return;
        }

        player.ContentId = toad_player.ContentId;
        Plugin.PluginLog.Verbose($"Player content id updated: {player.Name}@{player.WorldId}");
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    private static bool IsZoneVisit()
    {
        return ServiceContext.EncounterService.GetCurrentEncounter()?.IsZoneVisit == true;
    }

    private static void CountSighting(Player player)
    {
        if (IsZoneVisit())
        {
            player.OverworldSeenCount += 1;
        }
        else
        {
            player.SeenCount += 1;
        }
    }

    private void CreateNewPlayer(PlayerData toad_player, string key, bool is_current, IReadOnlyCollection<int> default_category_ids, GroupSource default_group_source, LocationData loc)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var player = new Player
        {
            Key = key,
            EntityId = toad_player.EntityId,
            ContentId = toad_player.ContentId,
            Name = toad_player.Name,
            WorldId = toad_player.HomeWorld,
            FreeCompany = PlayerFCHelper.CheckFreeCompany(toad_player.CompanyTag, loc.InContent() ||
                                                                                  toad_player.IsOutOfSight),
            Customize = toad_player.Customize,
            LastTerritoryType = (ushort)(is_current ? loc.TerritoryId : 0),
            Created = currentTime,
            FirstSeen = is_current ? currentTime : 0,
            IsCurrent = is_current,
            LastSeen = is_current ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : 0,
            SeenCount = is_current &&
                        !IsZoneVisit() ? 1 : 0,
            OverworldSeenCount = is_current &&
                                 IsZoneVisit() ? 1 : 0,
        };

        ServiceContext.PlayerDataService.AddPlayer(player);
        PlayerCategoryService.AssignCategoriesToPlayer(player.Id, default_category_ids, default_group_source);
        this.OnCurrentPlayerAdded?.Invoke(player);
    }

    private static void ApplyAppearance(Player player, PlayerData toad_player, LocationData loc)
    {
        if (player.Customize != null &&
            !StructuralComparisons.StructuralEqualityComparer.Equals(player.Customize, toad_player.Customize))
        {
            PlayerChangeService.AddCustomizeHistory(player.Id, player.Customize);
        }

        player.Customize = toad_player.Customize;
        player.FreeCompany = PlayerFCHelper.CheckFreeCompany(toad_player.CompanyTag, player.FreeCompany, loc.InContent());
    }

    private void FillAppearancesOnceSeen(List<Player> current_players, List<PlayerData> players)
    {
        if (PlayerEncounterService.FindEncounterLocation() is not { } loc)
        {
            return;
        }

        foreach (var seen in players.Where(p => !p.IsOutOfSight &&
                                                this.OutOfSightContentIds.Remove(p.ContentId)))
        {
            var player = current_players.FirstOrDefault(c => c.ContentId == seen.ContentId);
            if (player == null)
            {
                continue;
            }

            ApplyAppearance(player, seen, loc);
            SafeAction.Run(() => ServiceContext.PlayerDataService.UpdatePlayer(player), $"Failed to fill in the appearance of player {player.Id}.");
        }

        this.OutOfSightContentIds.UnionWith(players.Where(p => p.IsOutOfSight)
                                                   .Select(p => p.ContentId));
    }

    private Player UpdateExistingPlayer(Player player, PlayerData toad_player, bool is_current, LocationData loc)
    {
        if (is_current)
        {
            if (player.Name != toad_player.Name ||
                player.WorldId != toad_player.HomeWorld)
            {
                PlayerChangeService.AddNameWorldHistory(player.Id, player.Name, player.WorldId);
                ServiceContext.PlayerAlertService.SendPlayerNameWorldChangeAlert(player, player.Name, player.WorldId, toad_player.Name, toad_player.HomeWorld);
            }

            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            player.Key = PlayerKeyBuilder.Build(toad_player.Name, toad_player.HomeWorld);
            player.Name = toad_player.Name;
            player.WorldId = toad_player.HomeWorld;
            if (!toad_player.IsOutOfSight)
            {
                ApplyAppearance(player, toad_player, loc);
            }

            player.EntityId = toad_player.EntityId;
            player.ContentId = toad_player.ContentId;
            if (!PlayerEncounterService.AlreadyMetThisEncounter(player) &&
                !(IsZoneVisit() &&
                  Interactions.IsOpenWith(player)))
            {
                CountSighting(player);
            }

            player.LastTerritoryType = loc.TerritoryId;
            player.LastSeen = currentTime;
            player.IsCurrent = true;
            if (player.FirstSeen == 0)
            {
                player.FirstSeen = currentTime;
            }

            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }

        player = ServiceContext.PlayerDataService.GetPlayer(player.Id) ?? player;
        this.OnCurrentPlayerAdded?.Invoke(player);
        return player;
    }

    #endregion

    #region Nested Classes

    private readonly record struct YouThisFrame(ulong ContentId, uint JobId, bool IsDead, uint? PhantomJobId, uint[] StatusIds);

    #endregion
}
