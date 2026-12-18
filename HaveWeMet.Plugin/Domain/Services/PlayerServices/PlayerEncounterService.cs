using System;
using System.Linq;
using System.Numerics;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using System.Collections.Generic;
using System.Collections.Concurrent;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public class PlayerEncounterService
{
    #region Fields

    private static readonly ConcurrentDictionary<uint, byte> TerritoriesWithoutLocation = new();
    private static readonly uint[] RaidOnlyMarkers = [(uint)EncounterMarker.Soup];

    #endregion

    #region Methods

    public static void UpdatePlayerId(int originalPlayerId, int newPlayerId)
    {
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerId(originalPlayerId, newPlayerId);
        RepositoryContext.EncounterEventRepository.UpdatePlayerId(originalPlayerId, newPlayerId);
    }

    public static List<PlayerEncounter>? GetPlayerEncountersByPlayer(int playerId) =>
        RepositoryContext.PlayerEncounterRepository.GetAllByPlayerId(playerId);

    public static Dictionary<int, int> GetHuntPlayerCounts() =>
        RepositoryContext.PlayerEncounterRepository.GetHuntPlayerCounts();

    public static Dictionary<int, int> GetFatePlayerCounts() =>
        RepositoryContext.PlayerEncounterRepository.GetFatePlayerCounts();

    public static IEnumerable<PlayerTerritoryRow> GetPlayerTerritories() =>
        RepositoryContext.PlayerEncounterRepository.GetPlayerTerritories();

    public static bool DeletePlayerEncounter(int playerEncounterId) =>
        RefreshPlayersAfter(RepositoryContext.PlayerEncounterRepository.DeleteById(playerEncounterId));

    private static bool RefreshPlayersAfter(bool deleted)
    {
        if (deleted)
        {
            ServiceContext.PlayerDataService.RefreshAllPlayers();
        }

        return deleted;
    }

    public static Encounter? GetEncounter(int encounterId) =>
        RepositoryContext.EncounterRepository.GetEncounter(encounterId);

    public static List<PlayerEncounter> GetPlayerEncountersByEncounter(int encounterId) =>
        RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounterId) ?? [];

    public static List<EncounterListRow> GetEncounterListRows() =>
        RepositoryContext.EncounterRepository.GetEncounterListRows();

    public static bool SetEncounterCleared(int encounterId, bool cleared)
    {
        if (!RepositoryContext.EncounterRepository.SetCleared(encounterId, cleared))
        {
            return false;
        }

        if (cleared && GetEncounter(encounterId) is { } encounter)
        {
            ClearRewards.Apply(encounter);
        }

        return true;
    }

    public static bool DeleteEncounterForEveryone(int encounterId) =>
        DeleteEncountersForEveryone([encounterId]);

    public static bool DeleteEncountersForEveryone(List<int> encounterIds) =>
        RefreshPlayersAfter(RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(encounterIds));

    public static void DeletePlayerEncountersByPlayer(int playerId)
    {
        RepositoryContext.PlayerEncounterRepository.DeleteAllByPlayerId(playerId);
        RepositoryContext.EncounterEventRepository.DeleteByPlayerId(playerId);
    }

    public static int CreatePlayerEncounter(PlayerData toadPlayer, Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.CreatePlayerEncounter(): {toadPlayer.ContentId}, {player.Id}");
        if (player.Id == 0)
        {
            Plugin.PluginLog.Warning("Player Id is 0, cannot create player encounter.");
            return 0;
        }

        var encounter = ServiceContext.EncounterService.CurrentEncounter;
        var encId = encounter?.Id ?? 0;
        if (encId == 0)
        {
            Plugin.PluginLog.Verbose("Encounter Id is 0, cannot create player encounter.");
            return 0;
        }

        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encId);
        if (playerEncounter != null)
        {
            if (!encounter!.IsCompleted)
            {
                ReopenIfLeft(playerEncounter);
            }

            RepositoryContext.PlayerEncounterRepository.AddJob(playerEncounter.Id, toadPlayer.ClassJob);
            return playerEncounter.Id;
        }

        var visitSpot = VisitSpot(encounter!, toadPlayer);
        playerEncounter = new PlayerEncounter
        {
            PlayerId = player.Id,
            EncounterId = encId,
            JobId = toadPlayer.ClassJob,
            JobLvl = toadPlayer.Level,
            Deaths = encounter!.RecordsDeaths ? 0 : null,
            X = visitSpot?.Position.X,
            Z = visitSpot?.Position.Y,
            MapId = visitSpot?.MapId,
        };
        var playerEncounterId = RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(playerEncounter);
        PvpStats.SaveTier(encounter, player, playerEncounterId);
        if (encounter.QueuedWithContentIds.Contains(toadPlayer.ContentId))
        {
            AddMarker(encounter.Id, player.Id, EncounterMarker.QueuedTogether);
        }

        if (LocationOf(encounter) is { } location)
        {
            EncounterTallyService.Record(player, toadPlayer.ClassJob, location.TerritoryId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            PlayerTagService.AssignEncounterTags(player.Id, toadPlayer.ClassJob, location);
        }

        ServiceContext.PlayerCacheService.UpdatePlayer(player);
        return playerEncounterId;
    }

    private static (Vector2 Position, uint MapId)? VisitSpot(Encounter encounter, PlayerData toadPlayer)
    {
        if (!encounter.IsZoneVisit || toadPlayer.IsOutOfSight)
        {
            return null;
        }

        if (Plugin.ClientStateHandler.TerritoryType == encounter.TerritoryTypeId)
        {
            return (new Vector2(toadPlayer.Position.X, toadPlayer.Position.Z), Plugin.ClientStateHandler.MapId);
        }

        return ServiceContext.EncounterService.VisitDoor is { } door ? (door, ServiceContext.EncounterService.VisitDoorMap) : null;
    }

    public static bool AlreadyMetThisEncounter(Player player) =>
        ServiceContext.EncounterService.CurrentEncounter is { Id: > 0 } encounter
        && RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounter.Id) != null;

    public static void MarkLeftEarly(int encounterId)
    {
        foreach (var playerEncounter in GetPlayerEncountersByEncounter(encounterId).Where(HasLeft))
        {
            AddMarker(playerEncounter, EncounterMarker.LeftEarly);
        }
    }

    public static void MarkLeftEarly(PlayerEncounter playerEncounter) => AddMarker(playerEncounter, EncounterMarker.LeftEarly);

    public static void MarkSoup(int encounterId, int playerId)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(playerId, encounterId) is { } playerEncounter)
        {
            AddMarker(playerEncounter, EncounterMarker.Soup);
        }
    }

    public static bool MarkPartyFinderLeader(Encounter encounter, ulong leaderContentId)
    {
        var leaderId = leaderContentId == encounter.YourContentId
            ? AddYourCharacter(encounter, encounter.YourJobIds.FirstOrDefault())
            : ServiceContext.PlayerCacheService.GetPlayer(leaderContentId)?.Id;
        if (leaderId is not { } playerId || RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(playerId, encounter.Id) is not { } playerEncounter)
        {
            return false;
        }

        AddMarker(playerEncounter, EncounterMarker.PartyFinderLeader);
        return true;
    }

    public static void MarkYourselfSoup(Encounter encounter, uint jobId)
    {
        if (AddYourCharacter(encounter, jobId) is { } yourId)
        {
            MarkSoup(encounter.Id, yourId);
        }
    }

    public static int? AddYourCharacter(Encounter encounter, uint jobId, byte level = 0)
    {
        if (encounter.YourContentId is not { } contentId || ServiceContext.PlayerCacheService.GetPlayer(contentId) is not { IsYourCharacter: true } character)
        {
            return null;
        }

        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(character.Id, encounter.Id) == null)
        {
            RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(new PlayerEncounter
            {
                PlayerId = character.Id,
                EncounterId = encounter.Id,
                JobId = jobId,
                JobLvl = level,
            });
        }

        return character.Id;
    }

    public static List<uint> VisitMarkers(IEnumerable<uint> markerIds, uint territoryId = 0) =>
        markerIds.Where(markerId => !RaidOnlyMarkers.Contains(markerId) && !(markerId == (uint)EncounterMarker.RaidLead && DutyCategories.IsFieldOpVisit(territoryId))).ToList();

    public static IReadOnlyList<uint> RaidMarkers(EncounterEvent raid, int playerId)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(playerId, raid.EncounterId) is not { } playerEncounter)
        {
            return [];
        }

        var markers = new List<uint>();
        if (FieldOpRaids.IsBaldesionArsenal(raid) && HasMarker(playerEncounter, EncounterMarker.Soup))
        {
            markers.Add((uint)EncounterMarker.Soup);
        }

        if (HasMarker(playerEncounter, EncounterMarker.RaidLead))
        {
            markers.Add((uint)EncounterMarker.RaidLead);
        }

        return markers;
    }

    public static void MarkFirstToLeave(int encounterId)
    {
        var firstToLeave = GetPlayerEncountersByEncounter(encounterId)
            .Where(HasLeft)
            .MinBy(playerEncounter => playerEncounter.Ended);
        if (firstToLeave != null)
        {
            AddMarker(firstToLeave, EncounterMarker.FirstToLeave);
        }
    }

    public static void ToggleMarker(int encounterId, int playerId, EncounterMarker marker)
    {
        PlayerMarks.Invalidate();
        if (marker == EncounterMarker.Goat)
        {
            if (GetEncounter(encounterId) is { } encounter)
            {
                GoatMarks.Toggle(encounter, playerId);
            }

            return;
        }

        var playerEncounters = GetPlayerEncountersByEncounter(encounterId);
        var target = playerEncounters.FirstOrDefault(playerEncounter => playerEncounter.PlayerId == playerId);
        if (target == null)
        {
            return;
        }

        if (HasMarker(target, marker))
        {
            RemoveMarker(target, marker);
            return;
        }

        if (IsOnePerEncounter(marker))
        {
            foreach (var other in playerEncounters.Where(playerEncounter => playerEncounter != target))
            {
                RemoveMarker(other, marker);
            }
        }

        var exclusive = LeadMarkers.ExclusiveWith(marker).Select(other => (uint)other).ToHashSet();
        RepositoryContext.PlayerEncounterRepository.SetMarkers(target.Id, target.MarkerIds.Where(markerId => !exclusive.Contains(markerId)).Append((uint)marker));
    }

    private static bool IsOnePerEncounter(EncounterMarker marker) => marker == EncounterMarker.FirstToLeave;

    private static bool HasMarker(PlayerEncounter playerEncounter, EncounterMarker marker) =>
        playerEncounter.MarkerIds.Contains((uint)marker);

    private static void RemoveMarker(PlayerEncounter playerEncounter, EncounterMarker marker)
    {
        if (HasMarker(playerEncounter, marker))
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(playerEncounter.Id, playerEncounter.MarkerIds.Where(markerId => markerId != (uint)marker));
        }
    }

    public static void AddMarkers(PlayerEncounter playerEncounter, IEnumerable<EncounterMarker> markers)
    {
        var markerIds = playerEncounter.MarkerIds.Union(markers.Select(marker => (uint)marker)).ToList();
        if (markerIds.Count != playerEncounter.MarkerIds.Count)
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(playerEncounter.Id, markerIds);
        }
    }

    public static void AddMarker(int encounterId, int playerId, EncounterMarker marker)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(playerId, encounterId) is { } playerEncounter)
        {
            AddMarker(playerEncounter, marker);
        }
    }

    private static void AddMarker(PlayerEncounter playerEncounter, EncounterMarker marker)
    {
        if (!HasMarker(playerEncounter, marker))
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(playerEncounter.Id, playerEncounter.MarkerIds.Append((uint)marker));
        }
    }

    private static bool HasLeft(PlayerEncounter playerEncounter) => playerEncounter.Ended != 0;

    private static void ReopenIfLeft(PlayerEncounter playerEncounter)
    {
        if (!HasLeft(playerEncounter))
        {
            return;
        }

        playerEncounter.Ended = 0;
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
    }

    public static void AddDeath(Player player)
    {
        if (player.OpenPlayerEncounterId != 0 && ServiceContext.EncounterService.CurrentEncounter is { RecordsDeaths: true })
        {
            RepositoryContext.PlayerEncounterRepository.AddDeath(player.OpenPlayerEncounterId);
        }
    }

    public static void SetInParty(Player player) =>
        RepositoryContext.PlayerEncounterRepository.SetInParty(player.OpenPlayerEncounterId);

    public static void AddJobPair(Player player, JobPair pair)
    {
        if (player.OpenPlayerEncounterId == 0)
        {
            return;
        }

        RepositoryContext.PlayerEncounterRepository.AddJobPair(player.OpenPlayerEncounterId, pair);
        PhantomJobs.EnsureTag(pair.PhantomJobId);
    }

    public static void AddJob(Player player, uint jobId)
    {
        if (player.OpenPlayerEncounterId != 0)
        {
            RepositoryContext.PlayerEncounterRepository.AddJob(player.OpenPlayerEncounterId, jobId);
        }
    }

    public static LocationData? FindEncounterLocation() =>
        ServiceContext.EncounterService.CurrentEncounter is { } encounter ? LocationOf(encounter) : null;

    public static LocationData? LocationOf(Encounter encounter)
    {
        if (Sheets.Locations.TryGetValue(encounter.TerritoryTypeId, out var location))
        {
            return location;
        }

        if (TerritoriesWithoutLocation.TryAdd(encounter.TerritoryTypeId, 0))
        {
            Plugin.PluginLog.Warning($"Encounter {encounter.Id} is in territory {encounter.TerritoryTypeId}, which has no location entry, so players met there are not saved.");
        }

        return null;
    }

    public static void EndPlayerEncounters(int encounterId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.EndPlayerEncounters(): {encounterId}");
        var playerEncounters = RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounterId);
        if (playerEncounters == null || playerEncounters.Count == 0)
        {
            return;
        }

        var ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        foreach (var playerEncounter in playerEncounters)
        {
            if (HasLeft(playerEncounter))
            {
                continue;
            }

            playerEncounter.Ended = ended;
            RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
        }
    }

    public static void EndPlayerEncounter(Player player, Encounter? encounter)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.EndPlayerEncounter(): {player.Id}, {encounter?.Id}");
        if (encounter == null || encounter.Id == 0)
        {
            Plugin.PluginLog.Verbose("Encounter Id is 0, cannot end player encounter.");
            return;
        }

        if (player.OpenPlayerEncounterId == 0)
        {
            Plugin.PluginLog.Verbose("Player open encounter Id is 0, cannot end player encounter.");
            return;
        }

        if (!encounter.SaveEncounter)
        {
            Plugin.PluginLog.Verbose("Encounter is not set to save players, so won't try ending.");
            return;
        }

        var pEnc = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounter.Id);
        if (pEnc == null || HasLeft(pEnc))
        {
            return;
        }

        pEnc.Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(pEnc);
    }

    #endregion
}
