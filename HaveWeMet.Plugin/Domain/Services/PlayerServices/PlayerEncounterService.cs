using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using System.Collections.Concurrent;

namespace HaveWeMet;

public class PlayerEncounterService
{
    #region Fields

    private static readonly ConcurrentDictionary<uint, byte> TerritoriesWithoutLocation = new();
    private static readonly uint[] RaidOnlyMarkers = [(uint)EncounterMarker.Soup];

    #endregion

    #region Methods

    public static void UpdatePlayerId(int original_player_id, int new_player_id)
    {
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerId(original_player_id, new_player_id);
        RepositoryContext.EncounterEventRepository.UpdatePlayerId(original_player_id, new_player_id);
    }

    public static List<PlayerEncounter>? GetPlayerEncountersByPlayer(int player_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetAllByPlayerId(player_id);
    }

    public static Dictionary<int, int> GetHuntPlayerCounts()
    {
        return RepositoryContext.PlayerEncounterRepository.GetHuntPlayerCounts();
    }

    public static Dictionary<int, int> GetFatePlayerCounts()
    {
        return RepositoryContext.PlayerEncounterRepository.GetFatePlayerCounts();
    }

    public static IEnumerable<PlayerTerritoryDTO> GetPlayerTerritories()
    {
        return RepositoryContext.PlayerEncounterRepository.GetPlayerTerritories();
    }

    public static bool DeletePlayerEncounter(int player_encounter_id)
    {
        return RefreshPlayersAfter(RepositoryContext.PlayerEncounterRepository.DeleteById(player_encounter_id));
    }

    private static bool RefreshPlayersAfter(bool was_deleted)
    {
        if (was_deleted)
        {
            ServiceContext.PlayerDataService.RefreshAllPlayers();
        }

        return was_deleted;
    }

    public static Encounter? GetEncounter(int encounter_id)
    {
        return RepositoryContext.EncounterRepository.GetEncounter(encounter_id);
    }

    public static List<PlayerEncounter> GetPlayerEncountersByEncounter(int encounter_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounter_id) ?? [];
    }

    public static List<EncounterListItemDTO> GetEncounterListItems()
    {
        return RepositoryContext.EncounterRepository.GetEncounterListItems();
    }

    public static bool SetEncounterCleared(int encounter_id, bool is_cleared)
    {
        if (!RepositoryContext.EncounterRepository.SetCleared(encounter_id, is_cleared))
        {
            return false;
        }

        if (is_cleared &&
            GetEncounter(encounter_id) is { } changedEncounter)
        {
            ClearRewards.Apply(changedEncounter);
        }

        return true;
    }

    public static bool DeleteEncounterForEveryone(int encounter_id)
    {
        return DeleteEncountersForEveryone([encounter_id]);
    }

    public static bool DeleteEncountersForEveryone(List<int> encounter_ids)
    {
        return RefreshPlayersAfter(RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(encounter_ids));
    }

    public static void DeletePlayerEncountersByPlayer(int player_id)
    {
        RepositoryContext.PlayerEncounterRepository.DeleteAllByPlayerId(player_id);
        RepositoryContext.EncounterEventRepository.DeleteByPlayerId(player_id);
    }

    public static int CreatePlayerEncounter(PlayerData toad_player, Player met_player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.CreatePlayerEncounter(): {toad_player.ContentId}, {met_player.Id}");
        if (met_player.Id == 0)
        {
            Plugin.PluginLog.Warning("Player Id is 0, cannot create player encounter.");
            return 0;
        }

        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        var encId = currentEncounter?.Id ?? 0;
        if (encId == 0)
        {
            Plugin.PluginLog.Verbose("Encounter Id is 0, cannot create player encounter.");
            return 0;
        }

        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(met_player.Id, encId);
        if (playerEncounter != null)
        {
            if (!currentEncounter!.IsCompleted)
            {
                if (HasLeft(playerEncounter))
                {
                    playerEncounter.Ended = 0;
                    RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
                }
            }

            RepositoryContext.PlayerEncounterRepository.AddJob(playerEncounter.Id, toad_player.ClassJob);
            return playerEncounter.Id;
        }

        var visitSpot = VisitSpot(currentEncounter!, toad_player);
        playerEncounter = new PlayerEncounter
        {
            PlayerId = met_player.Id,
            EncounterId = encId,
            JobId = toad_player.ClassJob,
            JobLvl = toad_player.Level,
            Deaths = currentEncounter!.RecordsDeaths ? 0 : null,
            X = visitSpot?.Position.X,
            Z = visitSpot?.Position.Y,
            MapId = visitSpot?.MapId,
        };
        var playerEncounterId = RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(playerEncounter);
        PvpStats.SaveTier(currentEncounter, met_player, playerEncounterId);
        if (currentEncounter.QueuedWithContentIds.Contains(toad_player.ContentId))
        {
            AddMarker(currentEncounter.Id, met_player.Id, EncounterMarker.QueuedTogether);
        }

        if (TerritoryOf(currentEncounter) is { } encounterTerritory)
        {
            EncounterTallyService.Record(met_player, toad_player.ClassJob, encounterTerritory.TerritoryId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            PlayerTagService.AssignEncounterTags(met_player.Id, toad_player.ClassJob, encounterTerritory);
        }

        ServiceContext.PlayerCacheService.UpdatePlayer(met_player);
        return playerEncounterId;
    }

    private static (Vector2 Position, uint MapId)? VisitSpot(Encounter visit, PlayerData toad_player)
    {
        if (!visit.IsZoneVisit || toad_player.IsOutOfSight)
        {
            return null;
        }

        if (Plugin.ClientStateHandler.TerritoryType == visit.TerritoryTypeId)
        {
            return (new Vector2(toad_player.Position.X, toad_player.Position.Z), Plugin.ClientStateHandler.MapId);
        }

        return ServiceContext.EncounterService.VisitDoor is { } door ? (door, ServiceContext.EncounterService.VisitDoorMap) : null;
    }

    public static bool AlreadyMetThisEncounter(Player seen_player)
    {
        return ServiceContext.EncounterService.CurrentEncounter is { Id: > 0 } currentEncounter &&
               RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(seen_player.Id, currentEncounter.Id) != null;
    }

    public static void MarkLeftEarly(int encounter_id)
    {
        foreach (var playerEncounter in GetPlayerEncountersByEncounter(encounter_id).Where(HasLeft))
        {
            AddMarker(playerEncounter, EncounterMarker.LeftEarly);
        }
    }

    public static void MarkLeftEarly(PlayerEncounter player_encounter)
    {
        AddMarker(player_encounter, EncounterMarker.LeftEarly);
    }

    public static void MarkSoup(int encounter_id, int player_id)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player_id, encounter_id) is { } playerEncounter)
        {
            AddMarker(playerEncounter, EncounterMarker.Soup);
        }
    }

    public static bool MarkPartyFinderLeader(Encounter encounter, ulong leader_content_id)
    {
        var leaderId = leader_content_id == encounter.YourContentId
            ? AddYourCharacter(encounter, encounter.YourJobIds.FirstOrDefault())
            : ServiceContext.PlayerCacheService.GetPlayer(leader_content_id)?.Id;
        if (leaderId is not { } playerId ||
            RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(playerId, encounter.Id) is not { } playerEncounter)
        {
            return false;
        }

        AddMarker(playerEncounter, EncounterMarker.PartyFinderLeader);
        return true;
    }

    public static void MarkYourselfSoup(Encounter encounter, uint job_id)
    {
        if (AddYourCharacter(encounter, job_id) is { } yourId)
        {
            MarkSoup(encounter.Id, yourId);
        }
    }

    public static int? AddYourCharacter(Encounter encounter, uint job_id, byte level = 0)
    {
        if (encounter.YourContentId is not { } contentId ||
            ServiceContext.PlayerCacheService.GetPlayer(contentId) is not { IsYourCharacter: true } character)
        {
            return null;
        }

        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(character.Id, encounter.Id) == null)
        {
            RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(new PlayerEncounter
            {
                PlayerId = character.Id,
                EncounterId = encounter.Id,
                JobId = job_id,
                JobLvl = level,
            });
        }

        return character.Id;
    }

    public static List<uint> VisitMarkers(IEnumerable<uint> marker_ids, uint territory_id = 0)
    {
        return marker_ids.Where(m => !RaidOnlyMarkers.Contains(m) &&
                                     !(m == (uint)EncounterMarker.RaidLead &&
                                       DutyCategories.IsFieldOpVisit(territory_id)))
                         .ToList();
    }

    public static IReadOnlyList<uint> RaidMarkers(EncounterEvent raid, int player_id)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player_id, raid.EncounterId) is not { } playerEncounter)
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

    public static void MarkFirstToLeave(int encounter_id)
    {
        var firstToLeave = GetPlayerEncountersByEncounter(encounter_id)
            .Where(HasLeft)
            .MinBy(p => p.Ended);
        if (firstToLeave != null)
        {
            AddMarker(firstToLeave, EncounterMarker.FirstToLeave);
        }
    }

    public static void ToggleMarker(int encounter_id, int player_id, EncounterMarker marker)
    {
        MarkedPlayerLists.Invalidate();
        if (marker == EncounterMarker.Goat)
        {
            if (GetEncounter(encounter_id) is { } markedEncounter)
            {
                GoatMarks.Toggle(markedEncounter, player_id);
            }

            return;
        }

        var playerEncounters = GetPlayerEncountersByEncounter(encounter_id);
        var target = playerEncounters.FirstOrDefault(p => p.PlayerId == player_id);
        if (target == null)
        {
            return;
        }

        if (HasMarker(target, marker))
        {
            RemoveMarker(target, marker);
            return;
        }

        if (marker == EncounterMarker.FirstToLeave)
        {
            foreach (var otherPlayerEncounter in playerEncounters.Where(p => p != target))
            {
                RemoveMarker(otherPlayerEncounter, marker);
            }
        }

        var exclusive = LeadMarkers.ExclusiveWith(marker).Select(o => (uint)o)
                                                         .ToHashSet();
        RepositoryContext.PlayerEncounterRepository.SetMarkers(target.Id, target.MarkerIds.Where(m => !exclusive.Contains(m))
                                                                                          .Append((uint)marker));
    }

    private static bool HasMarker(PlayerEncounter player_encounter, EncounterMarker marker)
    {
        return player_encounter.MarkerIds.Contains((uint)marker);
    }

    private static void RemoveMarker(PlayerEncounter player_encounter, EncounterMarker marker)
    {
        if (HasMarker(player_encounter, marker))
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(player_encounter.Id, player_encounter.MarkerIds.Where(m => m != (uint)marker));
        }
    }

    public static void AddMarkers(PlayerEncounter player_encounter, IEnumerable<EncounterMarker> markers)
    {
        var markerIds = player_encounter.MarkerIds.Union(markers.Select(m => (uint)m))
                                                  .ToList();
        if (markerIds.Count != player_encounter.MarkerIds.Count)
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(player_encounter.Id, markerIds);
        }
    }

    public static void AddMarker(int encounter_id, int player_id, EncounterMarker marker)
    {
        if (RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player_id, encounter_id) is { } playerEncounter)
        {
            AddMarker(playerEncounter, marker);
        }
    }

    private static void AddMarker(PlayerEncounter player_encounter, EncounterMarker marker)
    {
        if (!HasMarker(player_encounter, marker))
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(player_encounter.Id, player_encounter.MarkerIds.Append((uint)marker));
        }
    }

    private static bool HasLeft(PlayerEncounter player_encounter)
    {
        return player_encounter.Ended != 0;
    }

    public static void AddDeath(Player dead_player)
    {
        if (dead_player.OpenPlayerEncounterId != 0 &&
            ServiceContext.EncounterService.CurrentEncounter is { RecordsDeaths: true })
        {
            RepositoryContext.PlayerEncounterRepository.AddDeath(dead_player.OpenPlayerEncounterId);
        }
    }

    public static void SetInParty(Player party_player)
    {
        RepositoryContext.PlayerEncounterRepository.SetInParty(party_player.OpenPlayerEncounterId);
    }

    public static void AddJobPair(Player player, JobPair pair)
    {
        if (player.OpenPlayerEncounterId == 0)
        {
            return;
        }

        RepositoryContext.PlayerEncounterRepository.AddJobPair(player.OpenPlayerEncounterId, pair);
        PhantomJobs.EnsureTag(pair.PhantomJobId);
    }

    public static void AddJob(Player player, uint job_id)
    {
        if (player.OpenPlayerEncounterId != 0)
        {
            RepositoryContext.PlayerEncounterRepository.AddJob(player.OpenPlayerEncounterId, job_id);
        }
    }

    public static Territory? FindEncounterTerritory()
    {
        return ServiceContext.EncounterService.CurrentEncounter is { } currentEncounter ? TerritoryOf(currentEncounter) : null;
    }

    public static Territory? TerritoryOf(Encounter encounter)
    {
        if (Sheets.TerritoryLookup.TryGetValue(encounter.TerritoryTypeId, out var encounterTerritory))
        {
            return encounterTerritory;
        }

        if (TerritoriesWithoutLocation.TryAdd(encounter.TerritoryTypeId, 0))
        {
            Plugin.PluginLog.Warning($"Encounter {encounter.Id} is in territory {encounter.TerritoryTypeId}, which has no location entry, so players met there are not saved.");
        }

        return null;
    }

    public static void EndPlayerEncounters(int encounter_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.EndPlayerEncounters(): {encounter_id}");
        var playerEncounters = RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounter_id);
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

    public static void EndPlayerEncounter(Player leaving_player, Encounter? ended_encounter)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.EndPlayerEncounter(): {leaving_player.Id}, {ended_encounter?.Id}");
        if (ended_encounter == null || ended_encounter.Id == 0)
        {
            Plugin.PluginLog.Verbose("Encounter Id is 0, cannot end player encounter.");
            return;
        }

        if (leaving_player.OpenPlayerEncounterId == 0)
        {
            Plugin.PluginLog.Verbose("Player open encounter Id is 0, cannot end player encounter.");
            return;
        }

        if (!ended_encounter.SaveEncounter)
        {
            Plugin.PluginLog.Verbose("Encounter is not set to save players, so won't try ending.");
            return;
        }

        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(leaving_player.Id, ended_encounter.Id);
        if (playerEncounter == null || HasLeft(playerEncounter))
        {
            return;
        }

        playerEncounter.Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
    }

    #endregion
}
