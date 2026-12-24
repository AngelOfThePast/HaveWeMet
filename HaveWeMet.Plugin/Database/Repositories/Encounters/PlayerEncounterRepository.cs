using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerEncounterRepository : RepositoryBase
{
    #region Constructors

    public PlayerEncounterRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public HashSet<int> GetPlayersWithEncounters() => this.Connection.Query<int>("SELECT DISTINCT player_id FROM player_encounters").ToHashSet();

    public List<EncounterTallyDTO> GetEncounterTallies()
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

        return this.Read<EncounterTallyDTO>(sql, null, "count player encounters");
    }

    public List<PlayerEncounter> GetAllByPlayerId(int player_id)
    {
        const string sql = "SELECT * FROM player_encounters WHERE player_id = @player_id ORDER BY created DESC";
        return this.ReadAs<PlayerEncounterDTO, PlayerEncounter>(sql, new { player_id }, $"get all player encounters by player id {player_id}");
    }

    public List<PlayerEncounter> GetAllByEncounterId(int encounter_id)
    {
        const string sql = "SELECT * FROM player_encounters WHERE encounter_id = @encounter_id ORDER BY created DESC";
        return this.ReadAs<PlayerEncounterDTO, PlayerEncounter>(sql, new { encounter_id }, $"get all player encounters by encounter id {encounter_id}");
    }

    public Dictionary<int, int> GetHuntPlayerCounts() => this.GetOverworldEventPlayerCounts("hunt_train");

    public List<PlayerDutyCountDTO> GetDutyCounts(int player_id)
    {
        const string sql = @"
            SELECT e.territory_type_id,
                   COUNT(DISTINCT e.id) AS seen,
                   COUNT(DISTINCT CASE WHEN e.cleared = 1 THEN e.id END) AS cleared
            FROM player_encounters pe
            JOIN encounters e ON e.id = pe.encounter_id
            WHERE pe.player_id = @player_id
              AND e.interaction = 0
              AND e.zone_visit = 0
              AND e.hunt_train = 0
              AND e.fate_farm = 0
            GROUP BY e.territory_type_id";

        return this.Read<PlayerDutyCountDTO>(sql, new { player_id }, "count a player's duties");
    }

    public Dictionary<uint, (int Seen, int Cleared)> GetFieldOpRaidCounts(int player_id)
    {
        const string sql = @"
            SELECT ev.game_id AS RaidId,
                   COUNT(DISTINCT ev.id) AS Seen,
                   COUNT(DISTINCT CASE WHEN ev.cleared = 1 THEN ev.id END) AS Cleared
            FROM encounter_event_players ep
            JOIN encounter_events ev ON ev.id = ep.event_id
            WHERE ep.player_id = @player_id
              AND ev.event_type = @raid_type
            GROUP BY ev.game_id";

        return this.Read<(long RaidId, int Seen, int Cleared)>(sql, new { player_id, raid_type = (int)EncounterEventType.FieldOpRaid }, "count a player's field operation raids")
                              .ToDictionary(r => (uint)r.RaidId, r => (r.Seen, r.Cleared));
    }

    public (int Hunts, int Fates) GetOverworldEventCounts(int player_id)
    {
        const string sql = @"
            SELECT COUNT(DISTINCT CASE WHEN e.hunt_train != 0 THEN e.id END) AS Hunts,
                   COUNT(DISTINCT CASE WHEN e.fate_farm != 0 THEN e.id END) AS Fates
            FROM player_encounters pe
            JOIN encounters e ON e.id = pe.encounter_id
            WHERE pe.player_id = @player_id";

        return this.ReadFirst<(int Hunts, int Fates)>(sql, new { player_id }, "count a player's hunts and FATEs");
    }

    public Dictionary<int, int> GetFatePlayerCounts() => this.GetOverworldEventPlayerCounts("fate_farm");

    private Dictionary<int, int> GetOverworldEventPlayerCounts(string event_column)
    {
        var sql = $@"SELECT pe.player_id AS player_id, COUNT(DISTINCT pe.encounter_id) AS encounter_count
                             FROM player_encounters pe
                             JOIN encounters e ON e.id = pe.encounter_id
                             WHERE e.{event_column} != 0
                             GROUP BY pe.player_id";
        return this.Read<PlayerTerritoryDTO>(sql, null, "get the players of overworld events").ToDictionary(r => r.player_id, r => (int)r.encounter_count);
    }

    public IEnumerable<PlayerTerritoryDTO> GetPlayerTerritories()
    {
        const string sql = @"SELECT pe.player_id AS player_id, e.territory_type_id AS territory_type_id, COUNT(DISTINCT pe.encounter_id) AS encounter_count
                             FROM player_encounters pe
                             JOIN encounters e ON e.id = pe.encounter_id
                             WHERE e.interaction = 0
                             GROUP BY pe.player_id, e.territory_type_id";
        return this.Read<PlayerTerritoryDTO>(sql, null, "get player territories");
    }

    public List<(int PlayerId, List<uint> MarkerIds)> GetMarkersBefore(List<int> player_ids, uint territory_id, long before)
    {
        if (player_ids.Count == 0)
        {
            return [];
        }

        const string sql = @"SELECT player_encounters.player_id AS PlayerId, player_encounters.marker_ids AS MarkerIds
                             FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                             WHERE player_encounters.player_id IN @player_ids AND encounters.territory_type_id = @territory_id AND encounters.created < @before AND player_encounters.marker_ids <> ''";
        return this.Read<PlayerMarkersDTO>(sql, new { player_ids, territory_id, before }, "get earlier markers").Select(r => (r.PlayerId, IdListFormat.Parse(r.MarkerIds)))
                                                                                                                .ToList();
    }

    public List<(int EncounterId, int PlayerId, uint JobId)> GetPlayersInRuns(List<int> encounter_ids)
    {
        if (encounter_ids.Count == 0)
        {
            return [];
        }

        const string sql = "SELECT encounter_id AS EncounterId, player_id AS PlayerId, job_id AS JobId FROM player_encounters WHERE encounter_id IN @encounterIds";
        return this.Read<EncounterPlayerDTO>(sql, new { encounterIds = encounter_ids }, "get the players in runs").Select(r => (r.EncounterId, r.PlayerId, (uint)r.JobId))
                                                                                                                  .ToList();
    }

    public List<(int PlayerId, List<uint> MarkerIds)> GetAllMarkers()
    {
        const string sql = "SELECT player_id AS PlayerId, marker_ids AS MarkerIds FROM player_encounters WHERE marker_ids <> ''";
        return this.Read<PlayerMarkersDTO>(sql, null, "get player markers").Select(r => (r.PlayerId, IdListFormat.Parse(r.MarkerIds)))
                                                                           .ToList();
    }

    public List<int> GetPlayerIdsInRatedRuns(EncounterRating rating)
    {
        const string sql = @"SELECT DISTINCT player_encounters.player_id
                             FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                             WHERE encounters.rating = @rating";
        return this.Read<int>(sql, new { rating = (int)rating }, "get players in rated runs");
    }

    public List<(int Id, int PlayerId, uint TerritoryId, bool IsHuntTrain, bool IsFateFarm, List<uint> MarkerIds)> GetRuns(List<int> player_ids)
    {
        if (player_ids.Count == 0)
        {
            return [];
        }

        const string sql = @"SELECT player_encounters.id AS Id, player_encounters.player_id AS PlayerId, encounters.territory_type_id AS TerritoryId, encounters.hunt_train AS HuntTrain, encounters.fate_farm AS FateFarm, player_encounters.marker_ids AS MarkerIds
                             FROM player_encounters JOIN encounters ON encounters.id = player_encounters.encounter_id
                             WHERE player_encounters.player_id IN @player_ids";
        return this.Read<PlayerRunDTO>(sql, new { player_ids }, "get the runs of players")
            .Select(r => (r.Id, r.PlayerId, (uint)r.TerritoryId, r.HuntTrain != 0, r.FateFarm != 0, IdListFormat.Parse(r.MarkerIds)))
            .ToList();
    }

    public PlayerEncounter? GetByPlayerIdAndEncId(int player_id, int encounter_id)
    {
        const string sql = "SELECT * FROM player_encounters WHERE player_id = @player_id AND encounter_id = @encounter_id LIMIT 1";
        var savedVisitDTO = this.ReadFirst<PlayerEncounterDTO>(
            sql,
            new { player_id, encounter_id }, $"get player encounter for player ID {player_id} and encounter ID {encounter_id}");
        return savedVisitDTO == null ? null : this.Mapper.Map<PlayerEncounter>(savedVisitDTO);
    }

    #endregion

    #region Add

    public int CreatePlayerEncounter(PlayerEncounter player_encounter)
    {
        var newVisitDTO = this.Mapper.Map<PlayerEncounterDTO>(player_encounter);
        SetCreateTimestamp(newVisitDTO);
        const string sql = @"
        INSERT INTO player_encounters
        (job_id, job_lvl, player_id, encounter_id, created, updated, ended, deaths, marker_ids, x, z, map_id)
        VALUES
        (@job_id, @job_lvl, @player_id, @encounter_id, @created, @updated, @ended, @deaths, @marker_ids, @x, @z, @map_id) RETURNING id";

        return this.Connection.ExecuteScalar<int>(sql, newVisitDTO);
    }

    #endregion

    #region Update

    public bool MoveToEncounter(int player_encounter_id, int encounter_id)
    {
        return this.Run("UPDATE player_encounters SET encounter_id = @encounter_id WHERE id = @id", new { id = player_encounter_id, encounter_id }, $"move player encounter {player_encounter_id} to encounter {encounter_id}");
    }

    public bool MergeInto(int from_id, int into_id)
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
        return this.Run(sql, new { from_id, into_id }, $"merge player encounter {from_id} into {into_id}");
    }

    public bool UpdatePlayerEncounter(PlayerEncounter player_encounter)
    {
        var changedVisitDTO = this.Mapper.Map<PlayerEncounterDTO>(player_encounter);
        SetUpdateTimestamp(changedVisitDTO);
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
        return this.Run(sql, changedVisitDTO, $"update player encounter with ID {player_encounter.Id}");
    }

    public bool AddDeath(int player_encounter_id)
    {
        const string sql = "UPDATE player_encounters SET deaths = COALESCE(deaths, 0) + 1 WHERE id = @id";
        return this.Run(sql, new { id = player_encounter_id }, $"add a death to player encounter {player_encounter_id}");
    }

    public bool SetInParty(int player_encounter_id)
    {
        return this.Run("UPDATE player_encounters SET in_party = 1 WHERE id = @id", new { id = player_encounter_id }, $"mark player encounter {player_encounter_id} as in your party");
    }

    public bool SetDeathsAndMisc(int player_encounter_id, int deaths, IReadOnlyList<int?> misc)
    {
        var values = misc.Concat(new int?[10]).ToArray();
        const string sql = @"UPDATE player_encounters SET deaths = @deaths, misc_int_1 = @misc_int_1, misc_int_2 = @misc_int_2, misc_int_3 = @misc_int_3,
            misc_int_4 = @misc_int_4, misc_int_5 = @misc_int_5, misc_int_6 = @misc_int_6, misc_int_7 = @misc_int_7, misc_int_8 = @misc_int_8, misc_int_9 = @misc_int_9, misc_int_10 = @misc_int_10 WHERE id = @id";
        return this.Run(sql, new { id = player_encounter_id, deaths, misc_int_1 = values[0], misc_int_2 = values[1], misc_int_3 = values[2], misc_int_4 = values[3], misc_int_5 = values[4], misc_int_6 = values[5], misc_int_7 = values[6], misc_int_8 = values[7], misc_int_9 = values[8], misc_int_10 = values[9] }, $"set results on player encounter {player_encounter_id}");
    }

    public bool SetBrawlerScore(int player_encounter_id, int score)
    {
        return this.Run("UPDATE player_encounters SET misc_int_3 = @score WHERE id = @id", new { id = player_encounter_id, score }, $"set the Keybound Brawler score on player encounter {player_encounter_id}");
    }

    public bool SetTier(int player_encounter_id, int tier, int rank)
    {
        const string sql = "UPDATE player_encounters SET misc_int_9 = @tier, misc_int_10 = @rank WHERE id = @id";
        return this.Run(sql, new { id = player_encounter_id, tier, rank }, $"set the PvP tier on player encounter {player_encounter_id}");
    }

    public void SetMarkers(IReadOnlyDictionary<int, List<uint>> marker_ids_by_id)
    {
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = "UPDATE player_encounters SET marker_ids = @marker_ids WHERE id = @id";
            this.Connection.Execute(sql, marker_ids_by_id.Select(e => new { id = e.Key, marker_ids = IdListFormat.Join(e.Value) }), transaction);
            transaction.Commit();
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, "Failed to set markers on several player encounters.");
        }
    }

    public bool SetMarkers(int player_encounter_id, IEnumerable<uint> marker_ids)
    {
        const string sql = "UPDATE player_encounters SET marker_ids = @marker_ids WHERE id = @id";
        return this.Run(sql, new { id = player_encounter_id, marker_ids = IdListFormat.Join(marker_ids) }, $"set markers on player encounter {player_encounter_id}");
    }

    public bool AddJobPair(int player_encounter_id, JobPair pair)
    {
        return this.Run($"UPDATE player_encounters SET {JobPairFormat.Append("job_pairs")} WHERE id = @id AND {JobPairFormat.IsNew("job_pairs")}", new { id = player_encounter_id, pair = JobPairFormat.Format(pair) }, $"add job pair {JobPairFormat.Format(pair)} to player encounter {player_encounter_id}");
    }

    public bool AddJob(int player_encounter_id, uint job_id)
    {
        return this.Run($"UPDATE player_encounters SET {JobListSql.Append} WHERE id = @id AND {JobListSql.IsNew}", new { id = player_encounter_id, job = (int)job_id }, $"add job {job_id} to player encounter {player_encounter_id}");
    }

    public int UpdatePlayerId(int original_player_id, int new_player_id)
    {
        try
        {
            this.Connection.Execute("UPDATE interactions SET player_id = @newPlayerId WHERE player_id = @originalPlayerId", new { newPlayerId = new_player_id, originalPlayerId = original_player_id });
            this.Connection.Execute("UPDATE interactions SET target_player_id = @newPlayerId WHERE target_player_id = @originalPlayerId", new { newPlayerId = new_player_id, originalPlayerId = original_player_id });
            const string updateSql = "UPDATE player_encounters SET player_id = @newPlayerId WHERE player_id = @originalPlayerId";

            return this.Connection.Execute(updateSql, new { newPlayerId = new_player_id, originalPlayerId = original_player_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {original_player_id} to {new_player_id}.");
            return 0;
        }
    }

    #endregion

    #region Delete

    public bool DeleteAllByPlayerId(int player_id)
    {
        const string sql = "DELETE FROM player_encounters WHERE player_id = @player_id";
        return this.Run(sql, new { player_id }, $"delete all player encounters by player id {player_id}");
    }

    public bool DeleteById(int player_encounter_id)
    {
        const string sql = @"
            DELETE FROM encounter_event_players
            WHERE (event_id, player_id) IN (
                SELECT encounter_events.id, player_encounters.player_id
                FROM player_encounters
                JOIN encounter_events ON encounter_events.encounter_id = player_encounters.encounter_id
                WHERE player_encounters.id = @id);
            DELETE FROM player_encounters WHERE id = @id;";
        return this.Run(sql, new { id = player_encounter_id }, $"delete player encounter {player_encounter_id}");
    }

    #endregion

    #region Nested Classes

    private sealed class PlayerRunDTO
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

    private sealed class EncounterPlayerDTO
    {
        #region Properties

        public int EncounterId { get; set; }

        public int PlayerId { get; set; }

        public long JobId { get; set; }

        #endregion
    }

    private sealed class PlayerMarkersDTO
    {
        #region Properties

        public int PlayerId { get; set; }

        public string MarkerIds { get; set; } = string.Empty;

        #endregion
    }

    #endregion
}
