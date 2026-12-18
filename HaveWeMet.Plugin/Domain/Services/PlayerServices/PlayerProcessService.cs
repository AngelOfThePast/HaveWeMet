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

    public void RegisterCurrentPlayer(Player player) => this.OnCurrentPlayerAdded?.Invoke(player);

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

    private void ProcessPlayers(List<PlayerData> objectPlayers, YouThisFrame you, FieldOpFrame? fieldOp, DeepDungeonFrame? deepDungeon, PartyFinderListing? partyFinder, HashSet<ulong> partyIds, HuntFrame? huntTrain, FateFrame? fate, VisitFrame? visit, SocialCircle? circle, EmoteFrame emotes)
    {
        try
        {
            ServiceContext.EncounterService.SyncVisit(visit);
            ServiceContext.EncounterService.RecordYourCharacter(you.ContentId);
            ServiceContext.EncounterService.RecordYourJob(you.JobId);
            ServiceContext.EncounterService.RecordPartyFinder(partyFinder);
            this.RecordYourDeath(you.IsDead);
            this.RemovePlayersFromLastEncounter();
            var currentPlayers = ServiceContext.PlayerCacheService.GetCurrentPlayers();
            this.RecordDeaths(currentPlayers, objectPlayers);
            this.RecordJobChanges(currentPlayers, objectPlayers);
            this.RecordJobPairs(currentPlayers, objectPlayers);
            RecordYourJobPair(you);
            this.RecordPartyMembers(currentPlayers, partyIds);
            this.RemovePlayersWhoLeft(currentPlayers, objectPlayers);
            var eventFrame = fieldOp ?? deepDungeon?.FloorSet;
            ServiceContext.FieldOpService.SyncEvent(eventFrame);
            this.AddNewPlayers(currentPlayers, OverworldAdmission.Admit(FieldOpService.Admit(objectPlayers, fieldOp), visit, circle));
            Interactions.Save(emotes, you.ContentId, objectPlayers);
            this.FillAppearancesOnceSeen(currentPlayers, objectPlayers);
            ServiceContext.FieldOpService.RecordEvent(objectPlayers, eventFrame, you.JobId, you.StatusIds, partyIds);
            ServiceContext.DeepDungeonService.Sync(deepDungeon);
            ServiceContext.HuntTrainService.Update(huntTrain, objectPlayers, partyIds, you.ContentId);
            ServiceContext.FateService.Update(fate, objectPlayers, partyIds, you.ContentId);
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

    private void RecordYourDeath(bool areYouDead)
    {
        var justDied = areYouDead && !this.WereYouDead;
        this.WereYouDead = areYouDead;
        if (!justDied)
        {
            return;
        }

        ServiceContext.EncounterService.AddYourDeath();
        ServiceContext.FieldOpService.RecordYourDeath();
    }

    private void RecordDeaths(List<Player> currentPlayers, List<PlayerData> objectPlayers)
    {
        foreach (var objectPlayer in objectPlayers)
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

            var player = currentPlayers.FirstOrDefault(current => current.ContentId == objectPlayer.ContentId);
            if (player == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddDeath(player), $"Failed to record a death for player {player.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordDeath(player.Id), $"Failed to record an event death for player {player.Id}.");
        }
    }

    private void RecordJobChanges(List<Player> currentPlayers, List<PlayerData> objectPlayers)
    {
        foreach (var objectPlayer in objectPlayers)
        {
            var hadJob = this.LastJobs.TryGetValue(objectPlayer.ContentId, out var lastJob);
            this.LastJobs[objectPlayer.ContentId] = objectPlayer.ClassJob;
            if (!hadJob || lastJob == objectPlayer.ClassJob)
            {
                continue;
            }

            var player = currentPlayers.FirstOrDefault(current => current.ContentId == objectPlayer.ContentId);
            if (player == null)
            {
                continue;
            }

            SafeAction.Run(() => PlayerEncounterService.AddJob(player, objectPlayer.ClassJob), $"Failed to record a job change for player {player.Id}.");
            SafeAction.Run(() => ServiceContext.FieldOpService.RecordJob(player.Id, objectPlayer.ClassJob), $"Failed to record an event job change for player {player.Id}.");
        }
    }

    private void RecordJobPairs(List<Player> currentPlayers, List<PlayerData> objectPlayers)
    {
        foreach (var objectPlayer in objectPlayers)
        {
            if (PhantomJobs.Of(objectPlayer.StatusIds) is not { } phantomJobId)
            {
                continue;
            }

            var player = currentPlayers.FirstOrDefault(current => current.ContentId == objectPlayer.ContentId);
            var pair = new JobPair(objectPlayer.ClassJob, phantomJobId);
            if (player is { OpenPlayerEncounterId: not 0 } && this.RecordedJobPairs.Add((player.OpenPlayerEncounterId, pair)))
            {
                SafeAction.Run(() => PlayerEncounterService.AddJobPair(player, pair), $"Failed to record a job pair for player {player.Id}.");
            }
        }
    }

    private void RecordPartyMembers(List<Player> currentPlayers, HashSet<ulong> partyIds)
    {
        foreach (var player in currentPlayers.Where(player => player.OpenPlayerEncounterId != 0 && partyIds.Contains(player.ContentId)))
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
        if (ServiceContext.EncounterService.GetCurrentEncounter() is not { } encounter || encounter.Id == this.LastEncounterId)
        {
            return;
        }

        this.LastEncounterId = encounter.Id;
        foreach (var player in ServiceContext.PlayerCacheService.GetCurrentPlayers().Where(player => !IsOpenIn(player, encounter.Id)).ToList())
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(player), $"Failed to remove player {player.Id} from the last encounter.");
        }
    }

    private static bool IsOpenIn(Player player, int encounterId) =>
        RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounterId) is { } playerEncounter && playerEncounter.Id == player.OpenPlayerEncounterId;

    private void RemovePlayersWhoLeft(List<Player> currentPlayers, List<PlayerData> objectPlayers)
    {
        var playersWhoLeft = currentPlayers
            .Where(currentPlayer => objectPlayers.All(objectPlayer => objectPlayer.ContentId != currentPlayer.ContentId))
            .ToList();

        foreach (var player in playersWhoLeft)
        {
            SafeAction.Run(() => this.RemoveCurrentPlayer(player), $"Failed to remove current player {player.Id}.");
        }
    }

    private void AddNewPlayers(List<Player> currentPlayers, List<PlayerData> objectPlayers)
    {
        var newPlayers = objectPlayers
            .Where(objectPlayer => currentPlayers.All(currentPlayer => currentPlayer.ContentId != objectPlayer.ContentId))
            .ToList();

        foreach (var player in newPlayers)
        {
            SafeAction.Run(() => this.AddOrUpdatePlayer(player), $"Failed to add or update player with ContentId {player.ContentId}.");
        }
    }

    public static void CreateNewPlayer(string name, uint worldId, ulong contentId = 0, bool isSeen = true)
    {
        var key = PlayerKeyBuilder.Build(name, worldId);
        var player = new Player
        {
            Key = key,
            Name = name,
            WorldId = worldId,
            ContentId = contentId,
            Created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

        if (isSeen)
        {
            player.FirstSeen = player.Created;
        }

        ServiceContext.PlayerDataService.AddPlayer(player);
    }

    public void SelectPlayer(string name, string worldName)
    {
        var worldId = Sheets.GetWorldIdByName(worldName);
        var player = ServiceContext.PlayerDataService.GetPlayer(name, worldId);
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }

        this.OnPlayerSelected?.Invoke(player, PlayerListFilter.AllPlayers);
    }

    public void SelectPlayer(int playerId)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found.");
            return;
        }
        this.OnPlayerSelected?.Invoke(player, PlayerListFilter.AllPlayers);
    }

    public void AddOrUpdatePlayer(PlayerData toadPlayer, bool isCurrent = true, bool isUserRequest = false, PlayerListFilter listFilter = PlayerListFilter.AllPlayers)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerProcessService.AddOrUpdatePlayer(): {toadPlayer.ContentId}, {toadPlayer.Name}, {toadPlayer.HomeWorld}, {isUserRequest}");
        var enc = ServiceContext.EncounterService.GetCurrentEncounter();
        var player = ServiceContext.PlayerDataService.GetPlayer(toadPlayer.ContentId, toadPlayer.Name, toadPlayer.HomeWorld);

        if (enc == null)
        {
            HandleContentIdUpdateOnly(player, toadPlayer);
            Plugin.PluginLog.Verbose("Encounter is missing.");
            return;
        }

        var raidSettings = ServiceContext.FieldOpService.RaidSettingsFor(toadPlayer);
        if (!(raidSettings?.AddPlayers ?? enc.SavePlayers) && !isUserRequest)
        {
            HandleContentIdUpdateOnly(player, toadPlayer);
            Plugin.PluginLog.Verbose("Encounter is not set to save players.");
            return;
        }

        if (PlayerEncounterService.LocationOf(enc) is not { } loc)
        {
            HandleContentIdUpdateOnly(player, toadPlayer);
            return;
        }

        var isSighting = isCurrent && !isUserRequest;
        if (player == null)
        {
            Plugin.PluginLog.Verbose("Player not found, creating new player.");
            var key = PlayerKeyBuilder.Build(toadPlayer.Name, toadPlayer.HomeWorld);
            this.CreateNewPlayer(toadPlayer, key, isSighting, raidSettings?.DefaultGroupIds ?? enc.DefaultCategoryIds, raidSettings?.DefaultGroupSource ?? enc.DefaultGroupSource, loc);
            player = ServiceContext.PlayerDataService.GetPlayer(toadPlayer.ContentId, toadPlayer.Name, toadPlayer.HomeWorld);
            if (player != null)
            {
                if (isUserRequest)
                {
                    this.OnPlayerSelected?.Invoke(player, listFilter);
                }
                else if (enc.SaveEncounter)
                {
                    player.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toadPlayer, player);
                }
            }
        }
        else if (isUserRequest)
        {
            Plugin.PluginLog.Verbose("Force load player, used for player search.");
            player = this.UpdateExistingPlayer(player, toadPlayer, isSighting, loc);
            this.OnPlayerSelected?.Invoke(player, listFilter);
        }
        else if (!player.IsCurrent)
        {
            Plugin.PluginLog.Verbose("Player found, updating existing player.");
            player = this.UpdateExistingPlayer(player, toadPlayer, isCurrent, loc);
            ServiceContext.PlayerAlertService.SendProximityAlert(player);
            if (enc.SaveEncounter)
            {
                player.OpenPlayerEncounterId = PlayerEncounterService.CreatePlayerEncounter(toadPlayer, player);
            }
        }
    }

    internal void RemoveCurrentPlayer(uint entityId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerProcessService.RemoveCurrentPlayer(): {entityId}");
        var player = ServiceContext.PlayerDataService.GetPlayer(entityId);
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

    private static void HandleContentIdUpdateOnly(Player? player, PlayerData toadPlayer)
    {
        if (player is not { ContentId: 0 })
        {
            return;
        }

        player.ContentId = toadPlayer.ContentId;
        Plugin.PluginLog.Verbose($"Player content id updated: {player.Name}@{player.WorldId}");
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    private static bool IsZoneVisit() => ServiceContext.EncounterService.GetCurrentEncounter()?.IsZoneVisit == true;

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

    private void CreateNewPlayer(PlayerData toadPlayer, string key, bool isCurrent, IReadOnlyCollection<int> defaultCategoryIds, GroupSource defaultGroupSource, LocationData loc)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var player = new Player
        {
            Key = key,
            EntityId = toadPlayer.EntityId,
            ContentId = toadPlayer.ContentId,
            Name = toadPlayer.Name,
            WorldId = toadPlayer.HomeWorld,
            FreeCompany = PlayerFCHelper.CheckFreeCompany(toadPlayer.CompanyTag, loc.InContent() || toadPlayer.IsOutOfSight),
            Customize = toadPlayer.Customize,
            LastTerritoryType = (ushort)(isCurrent ? loc.TerritoryId : 0),
            Created = currentTime,
            FirstSeen = isCurrent ? currentTime : 0,
            IsCurrent = isCurrent,
            LastSeen = isCurrent ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : 0,
            SeenCount = isCurrent && !IsZoneVisit() ? 1 : 0,
            OverworldSeenCount = isCurrent && IsZoneVisit() ? 1 : 0,
        };

        ServiceContext.PlayerDataService.AddPlayer(player);
        PlayerCategoryService.AssignCategoriesToPlayer(player.Id, defaultCategoryIds, defaultGroupSource);
        this.OnCurrentPlayerAdded?.Invoke(player);
    }

    private static void ApplyAppearance(Player player, PlayerData toadPlayer, LocationData loc)
    {
        if (player.Customize != null && !StructuralComparisons.StructuralEqualityComparer.Equals(player.Customize, toadPlayer.Customize))
        {
            PlayerChangeService.AddCustomizeHistory(player.Id, player.Customize);
        }

        player.Customize = toadPlayer.Customize;
        player.FreeCompany = PlayerFCHelper.CheckFreeCompany(toadPlayer.CompanyTag, player.FreeCompany, loc.InContent());
    }

    private void FillAppearancesOnceSeen(List<Player> currentPlayers, List<PlayerData> players)
    {
        if (PlayerEncounterService.FindEncounterLocation() is not { } loc)
        {
            return;
        }

        foreach (var seen in players.Where(player => !player.IsOutOfSight && this.OutOfSightContentIds.Remove(player.ContentId)))
        {
            var player = currentPlayers.FirstOrDefault(current => current.ContentId == seen.ContentId);
            if (player == null)
            {
                continue;
            }

            ApplyAppearance(player, seen, loc);
            SafeAction.Run(() => ServiceContext.PlayerDataService.UpdatePlayer(player), $"Failed to fill in the appearance of player {player.Id}.");
        }

        this.OutOfSightContentIds.UnionWith(players.Where(player => player.IsOutOfSight).Select(player => player.ContentId));
    }

    private Player UpdateExistingPlayer(Player player, PlayerData toadPlayer, bool isCurrent, LocationData loc)
    {
        if (isCurrent)
        {
            if (player.Name != toadPlayer.Name || player.WorldId != toadPlayer.HomeWorld)
            {
                PlayerChangeService.AddNameWorldHistory(player.Id, player.Name, player.WorldId);
                ServiceContext.PlayerAlertService.SendPlayerNameWorldChangeAlert(player, player.Name, player.WorldId, toadPlayer.Name, toadPlayer.HomeWorld);
            }

            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            player.Key = PlayerKeyBuilder.Build(toadPlayer.Name, toadPlayer.HomeWorld);
            player.Name = toadPlayer.Name;
            player.WorldId = toadPlayer.HomeWorld;
            if (!toadPlayer.IsOutOfSight)
            {
                ApplyAppearance(player, toadPlayer, loc);
            }

            player.EntityId = toadPlayer.EntityId;
            player.ContentId = toadPlayer.ContentId;
            if (!PlayerEncounterService.AlreadyMetThisEncounter(player) && !(IsZoneVisit() && Interactions.IsOpenWith(player)))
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
