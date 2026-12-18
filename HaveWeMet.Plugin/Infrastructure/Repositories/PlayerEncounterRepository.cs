using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerEncounterRepository : BaseRepository
{
    #region Constructors

    public PlayerEncounterRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public List<int> GetPlayersWithEncounters()
    {
        try
        {
            const string sql = "SELECT DISTINCT player_id FROM player_encounters";
            return this.Connection.Query<int>(sql).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get list of players with encounters.");
            return new List<int>();
        }
    }

    public List<EncounterTallyRow> GetEncounterTallies()
    {
        const string sql = @"
            SELECT player_encounters.player_id,
                   player_encounters.job_id,
                   encounters.territory_type_id,
                   encounters.hunt_train,
                   encounters.fate_farm,
                   COUNT(*) AS seen,
                   MAX(player_encounters.created) AS last_seen
            FROM player_encounters
            JOIN encounters ON encounters.id = player_encounters.encounter_id
            WHERE encounters.interaction = 0
            GROUP BY player_encounters.player_id, player_encounters.job_id, encounters.territory_type_id, encounters.hunt_train, encounters.fate_farm";

        try
        {
            return this.Connection.Query<EncounterTallyRow>(sql).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to count player encounters.");
            return [];
        }
    }

    public List<PlayerEncounter>? GetAllByPlayerId(int playerId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.GetAllByPlayerId(): {playerId}");
        try
        {
            const string sql = "SELECT * FROM player_encounters WHERE player_id = @player_id ORDER BY created DESC";
            var playerEncounterDTOs = this.Connection.Query<PlayerEncounterDTO>(sql, new { player_id = playerId }).ToList();
            return playerEncounterDTOs.Select(dto => this.Mapper.Map<PlayerEncounter>(dto)).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get all player encounters by player id {playerId}.");
            return null;
        }
    }

    public List<PlayerEncounter>? GetAllByEncounterId(int encounterId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.GetAllByEncounterId(): {encounterId}");
        try
        {
            const string sql = "SELECT * FROM player_encounters WHERE encounter_id = @encounter_id ORDER BY created DESC";
            var playerEncounterDTOs = this.Connection.Query<PlayerEncounterDTO>(sql, new { encounter_id = encounterId }).ToList();
            return playerEncounterDTOs.Select(dto => this.Mapper.Map<PlayerEncounter>(dto)).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get all player encounters by encounter id {encounterId}.");
            return null;
        }
    }

    public bool DeleteAllByPlayerId(int playerId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.DeleteAllByPlayerId(): {playerId}");
        try
        {
            const string sql = "DELETE FROM player_encounters WHERE player_id = @player_id";
            this.Connection.Execute(sql, new { player_id = playerId });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete all player encounters by player id {playerId}.");
            return false;
        }
    }

    public Dictionary<int, int> GetHuntPlayerCounts() => this.GetOverworldEventPlayerCounts("hunt_train");

    public Dictionary<int, int> GetFatePlayerCounts() => this.GetOverworldEventPlayerCounts("fate_farm");

    private Dictionary<int, int> GetOverworldEventPlayerCounts(string eventColumn)
    {
        try
        {
            var sql = $@"SELECT pe.player_id AS player_id, COUNT(DISTINCT pe.encounter_id) AS encounter_count
                                 FROM player_encounters pe
                                 JOIN encounters e ON e.id = pe.encounter_id
                                 WHERE e.{eventColumn} != 0
                                 GROUP BY pe.player_id";
            return this.Connection.Query<PlayerTerritoryRow>(sql).ToDictionary(row => row.player_id, row => (int)row.encounter_count);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get the players of overworld events.");
            return [];
        }
    }

    public IEnumerable<PlayerTerritoryRow> GetPlayerTerritories()
    {
        Plugin.PluginLog.Verbose("Entering PlayerEncounterRepository.GetPlayerTerritories()");
        try
        {
            const string sql = @"SELECT pe.player_id AS player_id, e.territory_type_id AS territory_type_id, COUNT(DISTINCT pe.encounter_id) AS encounter_count
                                 FROM player_encounters pe
                                 JOIN encounters e ON e.id = pe.encounter_id
                                 WHERE e.interaction = 0
                                 GROUP BY pe.player_id, e.territory_type_id";
            return this.Connection.Query<PlayerTerritoryRow>(sql).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get player territories.");
            return [];
        }
    }

    public bool DeleteById(int id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.DeleteById(): {id}");
        try
        {
            const string eventPlayersSql = @"
                DELETE FROM encounter_event_players
                WHERE (event_id, player_id) IN (
                    SELECT encounter_events.id, player_encounters.player_id
                    FROM player_encounters
                    JOIN encounter_events ON encounter_events.encounter_id = player_encounters.encounter_id
                    WHERE player_encounters.id = @id)";
            this.Connection.Execute(eventPlayersSql, new { id });

            const string sql = "DELETE FROM player_encounters WHERE id = @id";
            this.Connection.Execute(sql, new { id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player encounter {id}.");
            return false;
        }
    }

    public bool MoveToEncounter(int id, int encounterId)
    {
        try
        {
            this.Connection.Execute("UPDATE player_encounters SET encounter_id = @encounter_id WHERE id = @id", new { id, encounter_id = encounterId });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to move player encounter {id} to encounter {encounterId}.");
            return false;
        }
    }

    public bool MergeInto(int fromId, int intoId)
    {
        const string sql = @"
            UPDATE player_encounters SET
                in_party = MAX(in_party, (SELECT in_party FROM player_encounters WHERE id = @from_id)),
                deaths = CASE
                    WHEN deaths IS NULL AND (SELECT deaths FROM player_encounters WHERE id = @from_id) IS NULL THEN NULL
                    ELSE COALESCE(deaths, 0) + COALESCE((SELECT deaths FROM player_encounters WHERE id = @from_id), 0) END,
                ended = CASE
                    WHEN (SELECT ended FROM player_encounters WHERE id = @from_id) = 0 THEN 0
                    ELSE MAX(ended, (SELECT ended FROM player_encounters WHERE id = @from_id)) END
            WHERE id = @into_id;
            UPDATE players SET seen_count = MAX(0, seen_count - 1) WHERE id = (SELECT player_id FROM player_encounters WHERE id = @from_id);
            DELETE FROM player_encounters WHERE id = @from_id;";
        try
        {
            this.Connection.Execute(sql, new { from_id = fromId, into_id = intoId });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to merge player encounter {fromId} into {intoId}.");
            return false;
        }
    }

    public bool UpdatePlayerEncounter(PlayerEncounter playerEncounter)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.UpdatePlayerEncounter(): {playerEncounter.Id}");
        try
        {
            var playerEncounterDTO = this.Mapper.Map<PlayerEncounterDTO>(playerEncounter);
            SetUpdateTimestamp(playerEncounterDTO);
            const string sql = @"
            UPDATE player_encounters
            SET
                job_id = @job_id,
                job_lvl = @job_lvl,
                player_id = @player_id,
                encounter_id = @encounter_id,
                updated = @updated,
                ended = @ended
            WHERE id = @id";
            this.Connection.Execute(sql, playerEncounterDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update player encounter with ID {playerEncounter.Id}.", playerEncounter);
            return false;
        }
    }

    public bool AddDeath(int id)
    {
        try
        {
            const string sql = "UPDATE player_encounters SET deaths = COALESCE(deaths, 0) + 1 WHERE id = @id";
            this.Connection.Execute(sql, new { id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to add a death to player encounter {id}.");
            return false;
        }
    }

    public bool SetInParty(int id)
    {
        try
        {
            this.Connection.Execute("UPDATE player_encounters SET in_party = 1 WHERE id = @id", new { id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to mark player encounter {id} as in your party.");
            return false;
        }
    }

    public bool SetDeathsAndMisc(int id, int deaths, IReadOnlyList<int?> misc)
    {
        try
        {
            const string sql = @"UPDATE player_encounters SET deaths = @deaths, misc_int_1 = @misc_int_1, misc_int_2 = @misc_int_2, misc_int_3 = @misc_int_3,
                misc_int_4 = @misc_int_4, misc_int_5 = @misc_int_5, misc_int_6 = @misc_int_6, misc_int_7 = @misc_int_7, misc_int_8 = @misc_int_8, misc_int_9 = @misc_int_9, misc_int_10 = @misc_int_10 WHERE id = @id";
            this.Connection.Execute(sql, new { id, deaths, misc_int_1 = MiscAt(misc, 0), misc_int_2 = MiscAt(misc, 1), misc_int_3 = MiscAt(misc, 2), misc_int_4 = MiscAt(misc, 3), misc_int_5 = MiscAt(misc, 4), misc_int_6 = MiscAt(misc, 5), misc_int_7 = MiscAt(misc, 6), misc_int_8 = MiscAt(misc, 7), misc_int_9 = MiscAt(misc, 8), misc_int_10 = MiscAt(misc, 9) });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to set results on player encounter {id}.");
            return false;
        }
    }

    public bool SetBrawlerScore(int id, int score)
    {
        try
        {
            this.Connection.Execute("UPDATE player_encounters SET misc_int_3 = @score WHERE id = @id", new { id, score });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to set the Keybound Brawler score on player encounter {id}.");
            return false;
        }
    }

    public bool SetTier(int id, int tier, int rank)
    {
        try
        {
            const string sql = "UPDATE player_encounters SET misc_int_9 = @tier, misc_int_10 = @rank WHERE id = @id";
            this.Connection.Execute(sql, new { id, tier, rank });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to set the PvP tier on player encounter {id}.");
            return false;
        }
    }

    private static int? MiscAt(IReadOnlyList<int?> misc, int index) => index < misc.Count ? misc[index] : null;

    public List<(int PlayerId, List<uint> MarkerIds)> GetMarkersBefore(List<int> playerIds, uint territoryId, long before)
    {
        if (playerIds.Count == 0)
        {
            return [];
        }

        try
        {
            const string sql = @"SELECT player_encounters.player_id AS PlayerId, player_encounters.marker_ids AS MarkerIds
                                 FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                                 WHERE player_encounters.player_id IN @player_ids AND encounters.territory_type_id = @territory_id AND encounters.created < @before AND player_encounters.marker_ids <> ''";
            return this.Connection.Query<MarkerRow>(sql, new { player_ids = playerIds, territory_id = territoryId, before })
                .Select(row => (row.PlayerId, IdListFormat.Parse(row.MarkerIds)))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get earlier markers.");
            return [];
        }
    }

    public List<(int EncounterId, int PlayerId)> GetPlayersInRuns(List<int> encounterIds)
    {
        if (encounterIds.Count == 0)
        {
            return [];
        }

        try
        {
            const string sql = "SELECT DISTINCT encounter_id AS EncounterId, player_id AS PlayerId FROM player_encounters WHERE encounter_id IN @encounterIds";
            return this.Connection.Query<RunPlayerRow>(sql, new { encounterIds })
                .Select(row => (row.EncounterId, row.PlayerId))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get the players in runs.");
            return [];
        }
    }

    public List<(int PlayerId, List<uint> MarkerIds)> GetAllMarkers()
    {
        try
        {
            const string sql = "SELECT player_id AS PlayerId, marker_ids AS MarkerIds FROM player_encounters WHERE marker_ids <> ''";
            return this.Connection.Query<MarkerRow>(sql)
                .Select(row => (row.PlayerId, IdListFormat.Parse(row.MarkerIds)))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get player markers.");
            return [];
        }
    }

    public List<int> GetPlayerIdsInRatedRuns(EncounterRating rating)
    {
        try
        {
            const string sql = @"SELECT DISTINCT player_encounters.player_id
                                 FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                                 WHERE encounters.rating = @rating";
            return this.Connection.Query<int>(sql, new { rating = (int)rating }).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get players in rated runs.");
            return [];
        }
    }

    public List<(int Id, int PlayerId, uint TerritoryId, bool IsHuntTrain, bool IsFateFarm, List<uint> MarkerIds)> GetRuns(List<int> playerIds)
    {
        if (playerIds.Count == 0)
        {
            return [];
        }

        try
        {
            const string sql = @"SELECT player_encounters.id AS Id, player_encounters.player_id AS PlayerId, encounters.territory_type_id AS TerritoryId, encounters.hunt_train AS HuntTrain, encounters.fate_farm AS FateFarm, player_encounters.marker_ids AS MarkerIds
                                 FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                                 WHERE player_encounters.player_id IN @player_ids";
            return this.Connection.Query<RunRow>(sql, new { player_ids = playerIds })
                .Select(row => (row.Id, row.PlayerId, (uint)row.TerritoryId, row.HuntTrain != 0, row.FateFarm != 0, IdListFormat.Parse(row.MarkerIds)))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get the runs of players.");
            return [];
        }
    }

    public void SetMarkers(IReadOnlyDictionary<int, List<uint>> markerIdsById)
    {
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = "UPDATE player_encounters SET marker_ids = @marker_ids WHERE id = @id";
            this.Connection.Execute(sql, markerIdsById.Select(entry => new { id = entry.Key, marker_ids = IdListFormat.Join(entry.Value) }), transaction);
            transaction.Commit();
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, "Failed to set markers on several player encounters.");
        }
    }

    public bool SetMarkers(int id, IEnumerable<uint> markerIds)
    {
        try
        {
            const string sql = "UPDATE player_encounters SET marker_ids = @marker_ids WHERE id = @id";
            this.Connection.Execute(sql, new { id, marker_ids = IdListFormat.Join(markerIds) });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to set markers on player encounter {id}.");
            return false;
        }
    }

    public bool AddJobPair(int id, JobPair pair)
    {
        try
        {
            this.Connection.Execute($"UPDATE player_encounters SET {JobPairFormat.Append("job_pairs")} WHERE id = @id AND {JobPairFormat.IsNew("job_pairs")}", new { id, pair = JobPairFormat.Format(pair) });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to add job pair {JobPairFormat.Format(pair)} to player encounter {id}.");
            return false;
        }
    }

    public bool AddJob(int id, uint jobId)
    {
        try
        {
            this.Connection.Execute($"UPDATE player_encounters SET {JobListSql.Append} WHERE id = @id AND {JobListSql.IsNew}", new { id, job = (int)jobId });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to add job {jobId} to player encounter {id}.");
            return false;
        }
    }

    public int CreatePlayerEncounter(PlayerEncounter playerEncounter)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.CreatePlayerEncounter(): {playerEncounter.Id}");
        var playerEncounterDTO = this.Mapper.Map<PlayerEncounterDTO>(playerEncounter);
        SetCreateTimestamp(playerEncounterDTO);
        const string sql = @"
        INSERT INTO player_encounters
        (job_id, job_lvl, player_id, encounter_id, created, updated, ended, deaths, marker_ids, x, z, map_id)
        VALUES
        (@job_id, @job_lvl, @player_id, @encounter_id, @created, @updated, @ended, @deaths, @marker_ids, @x, @z, @map_id) RETURNING id";

        var newId = this.Connection.ExecuteScalar<int>(sql, playerEncounterDTO);
        return newId;
    }

    public PlayerEncounter? GetByPlayerIdAndEncId(int playerId, int encounterId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.GetByPlayerIdAndEncId(): {playerId}, {encounterId}");
        try
        {
            const string sql = "SELECT * FROM player_encounters WHERE player_id = @player_id AND encounter_id = @encounter_id LIMIT 1";
            var playerEncounterDTO = this.Connection.QueryFirstOrDefault<PlayerEncounterDTO>(
                sql,
                new { player_id = playerId, encounter_id = encounterId });
            return playerEncounterDTO == null ? null : this.Mapper.Map<PlayerEncounter>(playerEncounterDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player encounter for player ID {playerId} and encounter ID {encounterId}.");
            return null;
        }
    }

    public int UpdatePlayerId(int originalPlayerId, int newPlayerId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.UpdatePlayerId(): {originalPlayerId}, {newPlayerId}");
        try
        {
            this.Connection.Execute("UPDATE interactions SET player_id = @newPlayerId WHERE player_id = @originalPlayerId", new { newPlayerId, originalPlayerId });
            this.Connection.Execute("UPDATE interactions SET target_player_id = @newPlayerId WHERE target_player_id = @originalPlayerId", new { newPlayerId, originalPlayerId });
            const string updateSql = "UPDATE player_encounters SET player_id = @newPlayerId WHERE player_id = @originalPlayerId";

            var numberOfUpdatedRecords = this.Connection.Execute(updateSql, new { newPlayerId, originalPlayerId });
            return numberOfUpdatedRecords;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {originalPlayerId} to {newPlayerId}.");
            return 0;
        }
    }

    public bool CreatePlayerEncounters(List<PlayerEncounter> playerEncounters)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerEncounterRepository.CreatePlayerEncounters(): {playerEncounters}");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
            INSERT INTO player_encounters
            (job_id, job_lvl, player_id, encounter_id, created, updated, ended, deaths, marker_ids)
            VALUES
            (@job_id, @job_lvl, @player_id, @encounter_id, @created, @updated, @ended, @deaths, @marker_ids)";

            var playerEncounterDTOs = playerEncounters.Select(this.Mapper.Map<PlayerEncounterDTO>).ToList();

            this.Connection.Execute(sql, playerEncounterDTOs, transaction);
            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to insert player encounters batch.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion

    #region Nested Classes

    private sealed class RunRow
    {
        #region Properties

        public int Id { get; set; }

        public int PlayerId { get; set; }

        public long TerritoryId { get; set; }

        public int HuntTrain { get; set; }

        public int FateFarm { get; set; }

        public string MarkerIds { get; set; } = string.Empty;

        #endregion
    }

    private sealed class RunPlayerRow
    {
        #region Properties

        public int EncounterId { get; set; }

        public int PlayerId { get; set; }

        #endregion
    }

    private sealed class MarkerRow
    {
        #region Properties

        public int PlayerId { get; set; }

        public string MarkerIds { get; set; } = string.Empty;

        #endregion
    }

    #endregion
}
