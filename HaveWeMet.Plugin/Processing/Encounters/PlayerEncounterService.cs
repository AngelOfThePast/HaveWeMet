using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using System.Collections.Concurrent;

namespace HaveWeMet;

public class PlayerEncounterService
{
    #region Properties

    private static ConcurrentDictionary<uint, byte> TerritoriesWithoutLocation { get; } = new();
    private static uint[] RaidOnlyMarkers { get; } = [(uint)EncounterMarker.Soup];

    #endregion

    #region Get

    public static List<PlayerEncounter> GetPlayerEncountersByPlayer(int player_id) => RepositoryContext.PlayerEncounterRepository.GetAllByPlayerId(player_id);

    public static Dictionary<int, int> GetHuntPlayerCounts() => RepositoryContext.PlayerEncounterRepository.GetHuntPlayerCounts();

    public static Dictionary<int, int> GetFatePlayerCounts() => RepositoryContext.PlayerEncounterRepository.GetFatePlayerCounts();

    public static IEnumerable<PlayerTerritoryDTO> GetPlayerTerritories() => RepositoryContext.PlayerEncounterRepository.GetPlayerTerritories();

    public static Encounter? GetEncounter(int encounter_id) => RepositoryContext.EncounterRepository.GetEncounter(encounter_id);

    public static long LastRecordedAt(Encounter encounter)
    {
        return GetPlayerEncountersByEncounter(encounter.Id).Select(p => Math.Max(p.Created, p.Updated))
                                                           .Append(encounter.Updated)
                                                           .Max();
    }

    public static List<PlayerEncounter> GetPlayerEncountersByEncounter(int encounter_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounter_id);
    }

    public static List<EncounterListItemDTO> GetEncounterListItems() => RepositoryContext.EncounterRepository.GetEncounterListItems();

    public static bool AlreadyMetThisEncounter(Player seen_player)
    {
        var encounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;
        return encounterId > 0 && RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(seen_player.Id, encounterId) != null;
    }

    public static List<uint> VisitMarkers(IEnumerable<uint> marker_ids, uint territory_id = 0)
    {
        return marker_ids.Where(m => !RaidOnlyMarkers.Contains(m) && !(m == (uint)EncounterMarker.RaidLead && DutyCategories.IsFieldOpVisit(territory_id)))
                         .ToList();
    }

    public static IReadOnlyList<uint> RaidMarkers(EncounterEvent raid, int player_id)
    {
        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player_id, raid.EncounterId);
        if (playerEncounter == null)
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

    public static Territory? FindEncounterTerritory()
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        return currentEncounter == null ? null : TerritoryOf(currentEncounter);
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

    #endregion

    #region Add

    public static int? AddYourCharacter(Encounter encounter, uint job_id, byte level = 0)
    {
        var character = ServiceContext.PlayerCacheService.GetPlayer(encounter.YourContentId ?? 0);
        if (encounter.YourContentId == null || character?.IsYourCharacter != true)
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

    public static void AddMarkers(PlayerEncounter player_encounter, IEnumerable<EncounterMarker> markers)
    {
        var markerIds = player_encounter.MarkerIds.Union(markers.Select(m => (uint)m))
                                                  .ToList();
        if (markerIds.Count != player_encounter.MarkerIds.Count)
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(player_encounter.Id, markerIds);
        }
    }

    public static void AddDeath(Player dead_player)
    {
        if (dead_player.OpenPlayerEncounterId != 0 && ServiceContext.EncounterService.CurrentEncounter?.RecordsDeaths == true)
        {
            RepositoryContext.PlayerEncounterRepository.AddDeath(dead_player.OpenPlayerEncounterId);
        }
    }

    public static void AddJobPair(Player player, JobPair pair)
    {
        if (player.OpenPlayerEncounterId != 0)
        {
            RepositoryContext.PlayerEncounterRepository.AddJobPair(player.OpenPlayerEncounterId, pair);
            PhantomJobs.EnsureTag(pair.PhantomJobId);
        }
    }

    public static int CreatePlayerEncounter(PlayerData toad_player, Player met_player)
    {
        if (met_player.Id == 0)
        {
            Plugin.PluginLog.Warning("Player Id is 0, cannot create player encounter.");
            return 0;
        }

        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (currentEncounter == null || currentEncounter.Id == 0)
        {
            Plugin.PluginLog.Verbose("Encounter Id is 0, cannot create player encounter.");
            return 0;
        }

        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(met_player.Id, currentEncounter.Id);
        if (playerEncounter == null)
        {
            return StartPlayerEncounter(toad_player, met_player, currentEncounter);
        }

        if (HasLeft(playerEncounter) && !currentEncounter.IsCompleted)
        {
            playerEncounter.Ended = 0;
            RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
        }

        RepositoryContext.PlayerEncounterRepository.AddJob(playerEncounter.Id, toad_player.ClassJob);
        return playerEncounter.Id;
    }

    private static int StartPlayerEncounter(PlayerData toad_player, Player met_player, Encounter current_encounter)
    {
        var visitSpot = VisitSpot(current_encounter, toad_player);
        var playerEncounterId = RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(new PlayerEncounter
        {
            PlayerId = met_player.Id,
            EncounterId = current_encounter.Id,
            JobId = toad_player.ClassJob,
            JobLvl = toad_player.Level,
            Deaths = current_encounter.RecordsDeaths ? 0 : null,
            X = visitSpot?.Position.X,
            Z = visitSpot?.Position.Y,
            MapId = visitSpot?.MapId,
        });
        PvpStats.SaveTier(current_encounter, met_player, playerEncounterId);
        if (current_encounter.QueuedWithContentIds.Contains(toad_player.ContentId))
        {
            AddMarker(current_encounter.Id, met_player.Id, EncounterMarker.QueuedTogether);
        }

        var encounterTerritory = TerritoryOf(current_encounter);
        if (encounterTerritory != null)
        {
            EncounterTallyService.Record(met_player, toad_player.ClassJob, encounterTerritory.TerritoryId, Clock.Now);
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

        if (CurrentPlace.TerritoryId == visit.TerritoryTypeId)
        {
            return (new Vector2(toad_player.Position.X, toad_player.Position.Z), CurrentPlace.MapId);
        }

        var door = ServiceContext.EncounterService.VisitDoor;
        return door == null ? null : (door.Value, ServiceContext.EncounterService.VisitDoorMap);
    }

    public static void AddMarker(int encounter_id, int player_id, EncounterMarker marker)
    {
        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player_id, encounter_id);
        if (playerEncounter != null)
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

    public static void AddJob(Player player, uint job_id)
    {
        if (player.OpenPlayerEncounterId != 0)
        {
            RepositoryContext.PlayerEncounterRepository.AddJob(player.OpenPlayerEncounterId, job_id);
        }
    }

    #endregion

    #region Update

    public static void UpdatePlayerId(int original_player_id, int new_player_id)
    {
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerId(original_player_id, new_player_id);
        RepositoryContext.EncounterEventRepository.UpdatePlayerId(original_player_id, new_player_id);
    }

    public static bool SetEncounterCleared(int encounter_id, bool is_cleared)
    {
        var isSaved = RepositoryContext.EncounterRepository.SetCleared(encounter_id, is_cleared);
        var clearedEncounter = isSaved && is_cleared ? GetEncounter(encounter_id) : null;
        if (clearedEncounter != null)
        {
            ClearRewards.Apply(clearedEncounter);
        }

        return isSaved;
    }

    public static void MarkLeftEarly(int encounter_id)
    {
        foreach (var playerEncounter in GetPlayerEncountersByEncounter(encounter_id).Where(HasLeft))
        {
            AddMarker(playerEncounter, EncounterMarker.LeftEarly);
        }
    }

    public static void MarkLeftEarly(PlayerEncounter player_encounter) => AddMarker(player_encounter, EncounterMarker.LeftEarly);

    public static bool MarkPartyFinderLeader(Encounter encounter, ulong leader_content_id)
    {
        var leaderId = leader_content_id == encounter.YourContentId
            ? AddYourCharacter(encounter, encounter.YourJobIds.FirstOrDefault())
            : ServiceContext.PlayerCacheService.GetPlayer(leader_content_id)?.Id;
        var playerEncounter = leaderId == null ? null : RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(leaderId.Value, encounter.Id);
        if (playerEncounter != null)
        {
            AddMarker(playerEncounter, EncounterMarker.PartyFinderLeader);
        }

        return playerEncounter != null;
    }

    public static void MarkYourselfSoup(Encounter encounter, uint job_id)
    {
        var yourId = AddYourCharacter(encounter, job_id);
        if (yourId != null)
        {
            MarkSoup(encounter.Id, yourId.Value);
        }
    }

    public static void MarkSoup(int encounter_id, int player_id) => AddMarker(encounter_id, player_id, EncounterMarker.Soup);

    public static void MarkFirstToLeave(int encounter_id)
    {
        var firstToLeave = GetPlayerEncountersByEncounter(encounter_id).Where(HasLeft)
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
            ToggleGoat(encounter_id, player_id);
            return;
        }

        var playerEncounters = GetPlayerEncountersByEncounter(encounter_id);
        var target = playerEncounters.FirstOrDefault(p => p.PlayerId == player_id);
        if (target != null && HasMarker(target, marker))
        {
            RemoveMarker(target, marker);
        }
        else if (target != null)
        {
            GiveMarker(target, marker, playerEncounters);
        }
    }

    private static void ToggleGoat(int encounter_id, int player_id)
    {
        var markedEncounter = GetEncounter(encounter_id);
        if (markedEncounter != null)
        {
            GoatMarks.Toggle(markedEncounter, player_id);
        }
    }

    private static void GiveMarker(PlayerEncounter target, EncounterMarker marker, List<PlayerEncounter> player_encounters)
    {
        if (marker == EncounterMarker.FirstToLeave)
        {
            foreach (var otherPlayerEncounter in player_encounters.Where(p => p != target))
            {
                RemoveMarker(otherPlayerEncounter, marker);
            }
        }

        var replacedIds = LeadMarkers.ExclusiveWith(marker).Select(m => (uint)m);
        RepositoryContext.PlayerEncounterRepository.SetMarkers(target.Id, target.MarkerIds.Except(replacedIds)
                                                                                          .Append((uint)marker));
    }

    private static void RemoveMarker(PlayerEncounter player_encounter, EncounterMarker marker)
    {
        if (HasMarker(player_encounter, marker))
        {
            RepositoryContext.PlayerEncounterRepository.SetMarkers(player_encounter.Id, player_encounter.MarkerIds.Where(m => m != (uint)marker));
        }
    }

    public static void SetInParty(Player party_player) => RepositoryContext.PlayerEncounterRepository.SetInParty(party_player.OpenPlayerEncounterId);

    public static void EndPlayerEncounters(int encounter_id, long ended)
    {
        foreach (var playerEncounter in GetPlayerEncountersByEncounter(encounter_id).Where(p => !HasLeft(p)))
        {
            playerEncounter.Ended = ended;
            RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
        }
    }

    public static void EndPlayerEncounter(Player leaving_player, Encounter? ended_encounter)
    {
        if (ended_encounter == null || ended_encounter.Id == 0 || !ended_encounter.SaveEncounter || leaving_player.OpenPlayerEncounterId == 0)
        {
            return;
        }

        var playerEncounter = RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(leaving_player.Id, ended_encounter.Id);
        if (playerEncounter != null && !HasLeft(playerEncounter))
        {
            playerEncounter.Ended = Clock.Now;
            RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(playerEncounter);
        }
    }

    #endregion

    #region Delete

    public static bool DeletePlayerEncounter(int player_encounter_id)
    {
        return RefreshPlayersAfter(RepositoryContext.PlayerEncounterRepository.DeleteById(player_encounter_id));
    }

    public static bool DeleteEncounterForEveryone(int encounter_id)
    {
        return DeleteEncountersForEveryone([encounter_id]);
    }

    public static bool DeleteEncountersForEveryone(List<int> encounter_ids)
    {
        return RefreshPlayersAfter(RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(encounter_ids));
    }

    private static bool RefreshPlayersAfter(bool was_deleted)
    {
        if (was_deleted)
        {
            ServiceContext.PlayerDataService.RefreshAllPlayers();
        }

        return was_deleted;
    }

    public static void DeletePlayerEncountersByPlayer(int player_id)
    {
        RepositoryContext.PlayerEncounterRepository.DeleteAllByPlayerId(player_id);
        RepositoryContext.EncounterEventRepository.DeleteByPlayerId(player_id);
    }

    #endregion

    #region Helpers

    private static bool HasMarker(PlayerEncounter player_encounter, EncounterMarker marker) => player_encounter.MarkerIds.Contains((uint)marker);

    private static bool HasLeft(PlayerEncounter player_encounter) => player_encounter.Ended != 0;

    #endregion
}
