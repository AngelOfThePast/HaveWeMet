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

    public static IEnumerable<PlayerTerritoryRow> GetPlayerTerritories()
    {
        return RepositoryContext.PlayerEncounterRepository.GetPlayerTerritories();
    }

    public static bool DeletePlayerEncounter(int player_encounter_id)
    {
        return RefreshPlayersAfter(RepositoryContext.PlayerEncounterRepository.DeleteById(player_encounter_id));
    }

    private static bool RefreshPlayersAfter(bool deleted)
    {
        if (deleted)
        {
            ServiceContext.PlayerDataService.RefreshAllPlayers();
        }

        return deleted;
    }

    public static Encounter? GetEncounter(int encounter_id)
    {
        return RepositoryContext.EncounterRepository.GetEncounter(encounter_id);
    }

    public static List<PlayerEncounter> GetPlayerEncountersByEncounter(int encounter_id)
    {
        return RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounter_id) ?? [];
    }

    public static List<EncounterListRow> GetEncounterListRows()
    {
        return RepositoryContext.EncounterRepository.GetEncounterListRows();
    }

    public static bool SetEncounterCleared(int encounter_id, bool cleared)
    {
        if (!RepositoryContext.EncounterRepository.SetCleared(encounter_id, cleared))
        {
            return false;
        }

        if (cleared &&
            GetEncounter(encounter_id) is { } encounter)
        {
            ClearRewards.Apply(encounter);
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

    public static int CreatePlayerEncounter(PlayerData toad_player, Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.CreatePlayerEncounter(): {toad_player.ContentId}, {player.Id}");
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

            RepositoryContext.PlayerEncounterRepository.AddJob(playerEncounter.Id, toad_player.ClassJob);
            return playerEncounter.Id;
        }

        var visitSpot = VisitSpot(encounter!, toad_player);
        playerEncounter = new PlayerEncounter
        {
            PlayerId = player.Id,
            EncounterId = encId,
            JobId = toad_player.ClassJob,
            JobLvl = toad_player.Level,
            Deaths = encounter!.RecordsDeaths ? 0 : null,
            X = visitSpot?.Position.X,
            Z = visitSpot?.Position.Y,
            MapId = visitSpot?.MapId,
        };
        var playerEncounterId = RepositoryContext.PlayerEncounterRepository.CreatePlayerEncounter(playerEncounter);
        PvpStats.SaveTier(encounter, player, playerEncounterId);
        if (encounter.QueuedWithContentIds.Contains(toad_player.ContentId))
        {
            AddMarker(encounter.Id, player.Id, EncounterMarker.QueuedTogether);
        }

        if (LocationOf(encounter) is { } location)
        {
            EncounterTallyService.Record(player, toad_player.ClassJob, location.TerritoryId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            PlayerTagService.AssignEncounterTags(player.Id, toad_player.ClassJob, location);
        }

        ServiceContext.PlayerCacheService.UpdatePlayer(player);
        return playerEncounterId;
    }

    private static (Vector2 Position, uint MapId)? VisitSpot(Encounter encounter, PlayerData toad_player)
    {
        if (!encounter.IsZoneVisit ||
            toad_player.IsOutOfSight)
        {
            return null;
        }

        if (Plugin.ClientStateHandler.TerritoryType == encounter.TerritoryTypeId)
        {
            return (new Vector2(toad_player.Position.X, toad_player.Position.Z), Plugin.ClientStateHandler.MapId);
        }

        return ServiceContext.EncounterService.VisitDoor is { } door ? (door, ServiceContext.EncounterService.VisitDoorMap) : null;
    }

    public static bool AlreadyMetThisEncounter(Player player)
    {
        return ServiceContext.EncounterService.CurrentEncounter is { Id: > 0 } encounter &&
               RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, encounter.Id) != null;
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
        if (FieldOpRaids.IsBaldesionArsenal(raid) &&
            HasMarker(playerEncounter, EncounterMarker.Soup))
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
        PlayerMarks.Invalidate();
        if (marker == EncounterMarker.Goat)
        {
            if (GetEncounter(encounter_id) is { } encounter)
            {
                GoatMarks.Toggle(encounter, player_id);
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

        if (IsOnePerEncounter(marker))
        {
            foreach (var other in playerEncounters.Where(p => p != target))
            {
                RemoveMarker(other, marker);
            }
        }

        var exclusive = LeadMarkers.ExclusiveWith(marker).Select(o => (uint)o)
                                                         .ToHashSet();
        RepositoryContext.PlayerEncounterRepository.SetMarkers(target.Id, target.MarkerIds.Where(m => !exclusive.Contains(m))
                                                                                          .Append((uint)marker));
    }

    private static bool IsOnePerEncounter(EncounterMarker marker)
    {
        return marker == EncounterMarker.FirstToLeave;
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

    private static void ReopenIfLeft(PlayerEncounter player_encounter)
    {
        if (!HasLeft(player_encounter))
        {
            return;
        }

        player_encounter.Ended = 0;
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(player_encounter);
    }

    public static void AddDeath(Player player)
    {
        if (player.OpenPlayerEncounterId != 0 &&
            ServiceContext.EncounterService.CurrentEncounter is { RecordsDeaths: true })
        {
            RepositoryContext.PlayerEncounterRepository.AddDeath(player.OpenPlayerEncounterId);
        }
    }

    public static void SetInParty(Player player)
    {
        RepositoryContext.PlayerEncounterRepository.SetInParty(player.OpenPlayerEncounterId);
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

    public static LocationData? FindEncounterLocation()
    {
        return ServiceContext.EncounterService.CurrentEncounter is { } encounter ? LocationOf(encounter) : null;
    }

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

    public static void EndPlayerEncounters(int encounter_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterService.EndPlayerEncounters(): {encounter_id}");
        var playerEncounters = RepositoryContext.PlayerEncounterRepository.GetAllByEncounterId(encounter_id);
        if (playerEncounters == null ||
            playerEncounters.Count == 0)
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
        if (encounter == null ||
            encounter.Id == 0)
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
        if (pEnc == null ||
            HasLeft(pEnc))
        {
            return;
        }

        pEnc.Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        RepositoryContext.PlayerEncounterRepository.UpdatePlayerEncounter(pEnc);
    }

    #endregion
}
