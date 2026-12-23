using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class EncounterRepository : RepositoryBase
{
    #region Constructors

    public EncounterRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public Encounter? GetOpenEncounter()
    {
        const string sql = @"
                            SELECT *
                            FROM encounters
                            WHERE ended = 0
                            ORDER BY created DESC
                            LIMIT 1";
        var openEncounterDTO = this.ReadFirst<EncounterDTO>(sql, null, "get the open encounter");
        return openEncounterDTO == null ? null : this.Mapper.Map<Encounter>(openEncounterDTO);
    }

    public Encounter? GetLatestEncounter()
    {
        var latestEncounterDTO = this.ReadFirst<EncounterDTO>("SELECT * FROM encounters WHERE interaction = 0 ORDER BY MAX(ended, created) DESC, id DESC LIMIT 1", null, "get the latest encounter");
        return latestEncounterDTO == null ? null : this.Mapper.Map<Encounter>(latestEncounterDTO);
    }

    public List<Encounter> GetAllEncounters()
    {
        const string sql = @"
                                SELECT *
                                FROM encounters
                                ORDER BY created DESC";
        return this.ReadAs<EncounterDTO, Encounter>(sql, null, "get all encounters");
    }

    public List<CharacterEncounterDTO> GetCharacterEncounters()
    {
        const string sql = @"SELECT your_content_id AS content_id, your_jobs AS your_jobs, territory_type_id AS territory_type_id,
                                    COUNT(*) AS count, MAX(created) AS last_played
                             FROM encounters
                             WHERE your_content_id IS NOT NULL
                             GROUP BY your_content_id, your_jobs, territory_type_id";
        return this.Read<CharacterEncounterDTO>(sql, null, "read encounters by character");
    }

    public List<Encounter> GetEncountersForCharacter(ulong content_id)
    {
        const string sql = "SELECT * FROM encounters WHERE your_content_id = @content_id ORDER BY created DESC";
        return this.ReadAs<EncounterDTO, Encounter>(sql, new { content_id = (long)content_id }, $"get encounters for character {content_id}");
    }

    public List<Encounter> GetAllOpenEncounters()
    {
        const string sql = @"
                            SELECT *
                            FROM encounters
                            WHERE ended = 0
                            ORDER BY created DESC";
        return this.ReadAs<EncounterDTO, Encounter>(sql, null, "get all open encounters");
    }

    public List<EncounterListItemDTO> GetEncounterListItems()
    {
        const string sql = @"SELECT e.id AS id, e.created AS created, e.territory_type_id AS territory_type_id, e.cleared AS cleared, e.ranked AS ranked, e.hunt_train AS hunt_train, e.hunt_label AS hunt_label, e.fate_farm AS fate_farm, e.zone_visit AS zone_visit, e.interaction AS interaction, e.ward AS ward, e.world_id AS world_id, e.ended AS ended, e.your_content_id AS your_content_id, e.session_started AS session_started,
                                    EXISTS (SELECT 1 FROM player_encounters pe WHERE pe.encounter_id = e.id) AS has_players
                             FROM encounters e
                             ORDER BY e.created DESC";
        return this.Read<EncounterListItemDTO>(sql, null, "get the encounter list");
    }

    public List<DutyRunDTO> GetDutyRuns()
    {
        const string sql = @"SELECT e.id AS id, e.created AS created, e.ended AS ended, e.territory_type_id AS territory_type_id, e.cleared AS cleared, e.your_content_id AS your_content_id,
                                    COALESCE(CASE WHEN e.cleared = 1 AND e.party_finder_listing_id IS NOT NULL THEN (SELECT pe.player_id FROM player_encounters pe WHERE pe.encounter_id = e.id AND ',' || pe.marker_ids || ',' LIKE @leaderMarker LIMIT 1) END, 0) AS leader_id,
                                    e.party_finder_listing_id IS NOT NULL AS from_party_finder,
                                    COALESCE(CASE WHEN e.party_finder_listing_id IS NULL THEN
                                        (SELECT group_concat(pe.player_id) FROM player_encounters pe JOIN players p ON p.id = pe.player_id
                                         WHERE pe.encounter_id = e.id AND (e.your_content_id IS NULL OR p.content_id <> e.your_content_id)
                                         AND (pe.in_party = 1 OR NOT EXISTS (SELECT 1 FROM player_encounters other WHERE other.encounter_id = e.id AND other.in_party = 1))) END, '') AS party
                             FROM encounters e
                             WHERE e.zone_visit = 0 AND e.hunt_train = 0 AND e.interaction = 0 AND e.fate_farm = 0";
        return this.Read<DutyRunDTO>(sql, new { leaderMarker = $"%,{(int)EncounterMarker.PartyFinderLeader},%" }, "get duty runs");
    }

    public (EncounterRating Rating, string Notes) GetMemory(int encounter_id)
    {
        var savedMemory = this.ReadFirst<EncounterMemoryDTO>("SELECT rating AS Rating, notes AS Notes FROM encounters WHERE id = @id", new { id = encounter_id }, $"load the notes of encounter {encounter_id}");
        return ((EncounterRating)(savedMemory?.Rating ?? 0), savedMemory?.Notes ?? string.Empty);
    }

    public Dictionary<int, EncounterRating> GetRatings()
    {
        return this.Read<(int Id, int Rating)>("SELECT id, rating FROM encounters WHERE rating IS NOT NULL", null, "load encounter ratings").ToDictionary(r => r.Id, r => (EncounterRating)r.Rating);
    }

    public Dictionary<int, int> GetPinnedRuns()
    {
        return this.Read<(int PlayerId, int EncounterId)>("SELECT id, pinned_encounter_id FROM players WHERE pinned_encounter_id IS NOT NULL", null, "load pinned runs")
            .ToDictionary(r => r.PlayerId, r => r.EncounterId);
    }

    public LongestPull? GetLongestPull(int encounter_id)
    {
        const string sql = "SELECT longest_pull_number AS Number, longest_pull_ms AS Milliseconds, longest_pull_boss AS BossNameId, longest_pull_hp AS HpTenths FROM encounters WHERE id = @id AND longest_pull_ms IS NOT NULL";
        return this.Read<LongestPullDTO>(sql, new { id = encounter_id }, $"get the longest pull for encounter {encounter_id}").Select(r => new LongestPull(r.Number, r.Milliseconds, (uint)r.BossNameId, r.HpTenths))
                                                                                                                              .FirstOrDefault();
    }

    public List<int> GetEmptyZoneVisitIds()
    {
        return this.Read<int>("SELECT e.id FROM encounters e WHERE e.zone_visit = 1 AND e.ended <> 0 AND NOT EXISTS (SELECT 1 FROM player_encounters pe WHERE pe.encounter_id = e.id)", null, "list empty zone visits");
    }

    public long? LatestSessionSince(long since)
    {
        const string sql = @"SELECT session_started FROM encounters
                             WHERE session_started IS NOT NULL AND (ended = 0 OR ended >= @since)
                             ORDER BY created DESC LIMIT 1";
        return this.ReadFirst<long?>(sql, new { since }, "find the latest login session");
    }

    public Encounter? GetEncounter(int encounter_id)
    {
        const string sql = @"
                            SELECT *
                            FROM encounters
                            WHERE id = @id";
        var savedEncounterDTO = this.ReadFirst<EncounterDTO>(sql, new { id = encounter_id }, $"get encounter by id {encounter_id}");
        return savedEncounterDTO == null ? null : this.Mapper.Map<Encounter>(savedEncounterDTO);
    }

    public Dictionary<int, List<int>> GetEncounterIdsByPlayer()
    {
        return this.Connection.Query<(int PlayerId, int EncounterId)>("SELECT player_id, encounter_id FROM player_encounters")
                              .GroupBy(p => p.PlayerId)
                              .ToDictionary(g => g.Key, g => g.Select(p => p.EncounterId)
                                                              .ToList());
    }

    #endregion

    #region Add

    public int CreateEncounter(Encounter new_encounter)
    {
        var newEncounterDTO = this.Mapper.Map<EncounterDTO>(new_encounter);
        SetCreateTimestamp(newEncounterDTO);
        const string insertSql = @"
    INSERT INTO encounters
    (
        created,
        updated,
        territory_type_id,
        ended,
        cleared,
        your_jobs,
        your_job_pairs,
        wipes,
        your_deaths,
        your_content_id,
        misc_int_1,
        misc_int_2,
        misc_int_3,
        misc_int_4,
        misc_int_5,
        misc_int_6,
        misc_int_7,
        ranked,
        zone_visit,
        ward,
        world_id,
        session_started,
        roulette_id
    )
    VALUES
    (
        @created,
        @updated,
        @territory_type_id,
        @ended,
        @cleared,
        @your_jobs,
        @your_job_pairs,
        @wipes,
        @your_deaths,
        @your_content_id,
        @misc_int_1,
        @misc_int_2,
        @misc_int_3,
        @misc_int_4,
        @misc_int_5,
        @misc_int_6,
        @misc_int_7,
        @ranked,
        @zone_visit,
        @ward,
        @world_id,
        @session_started,
        @roulette_id
    ) RETURNING id";
        return this.Insert(insertSql, newEncounterDTO, "create encounter");
    }

    #endregion

    #region Update

    public void SetRating(int encounter_id, EncounterRating rating)
    {
        this.Run("UPDATE encounters SET rating = @rating WHERE id = @id", new { id = encounter_id, rating = rating == EncounterRating.None ? (int?)null : (int)rating }, $"save the rating of encounter {encounter_id}");
    }

    public void SetNotes(int encounter_id, string notes)
    {
        this.Run("UPDATE encounters SET notes = @notes WHERE id = @id", new { id = encounter_id, notes = notes.Length == 0 ? null : notes }, $"save the notes of encounter {encounter_id}");
    }

    public bool SetPinnedRun(int player_id, int? encounter_id)
    {
        return this.Run("UPDATE players SET pinned_encounter_id = @encounterId WHERE id = @playerId", new { playerId = player_id, encounterId = encounter_id }, $"pin encounter {encounter_id} for player {player_id}");
    }

    public void KeepLongestPull(int encounter_id, LongestPull pull)
    {
        const string sql = @"UPDATE encounters SET longest_pull_number = @number, longest_pull_ms = @ms, longest_pull_boss = @boss, longest_pull_hp = @hp
                             WHERE id = @id AND (longest_pull_ms IS NULL OR longest_pull_ms < @ms)";
        this.Run(sql, new { id = encounter_id, number = pull.Number, ms = pull.Milliseconds, boss = (long)pull.BossNameId, hp = pull.HpTenths }, $"save the longest pull for encounter {encounter_id}");
    }

    public bool SetCleared(int encounter_id, bool is_cleared)
    {
        const string sql = "UPDATE encounters SET cleared = @cleared, updated = @updated WHERE id = @id";
        return this.Run(sql, new { id = encounter_id, cleared = is_cleared ? 1 : 0, updated = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }, $"set cleared state for encounter {encounter_id}");
    }

    public bool UpdateEncounter(Encounter changed_encounter)
    {
        var changedEncounterDTO = this.Mapper.Map<EncounterDTO>(changed_encounter);
        SetUpdateTimestamp(changedEncounterDTO);
        const string sql = @"
                            UPDATE encounters
                            SET
                                territory_type_id = @territory_type_id,
                                ended = @ended,
                                cleared = @cleared,
                                your_jobs = @your_jobs,
                                your_job_pairs = @your_job_pairs,
                                wipes = @wipes,
                                your_deaths = @your_deaths,
                                your_content_id = @your_content_id,
                                misc_int_1 = @misc_int_1,
                                misc_int_2 = @misc_int_2,
                                misc_int_3 = @misc_int_3,
                                misc_int_4 = @misc_int_4,
                                misc_int_5 = @misc_int_5,
                                misc_int_6 = @misc_int_6,
                                misc_int_7 = @misc_int_7,
                                ranked = @ranked,
                                zone_visit = @zone_visit,
                                ward = @ward,
                                world_id = @world_id,
                                party_finder_message = @party_finder_message,
                                party_finder_objective = @party_finder_objective,
                                party_finder_tags = @party_finder_tags,
                                party_finder_listing_id = @party_finder_listing_id,
                                updated = @updated
                            WHERE id = @id";
        return this.Run(sql, changedEncounterDTO, "update encounter");
    }

    #endregion

    #region Delete

    public bool DeleteEncountersWithRelations(List<int> encounter_ids)
    {
        using var transaction = this.Connection.BeginTransaction();
        var deleted = new { encounter_ids };
        try
        {
            this.Connection.Execute("UPDATE deep_dungeon_saves SET encounter_id = NULL WHERE encounter_id IN @encounter_ids", deleted, transaction);

            this.Connection.Execute("DELETE FROM encounter_event_players WHERE event_id IN (SELECT id FROM encounter_events WHERE encounter_id IN @encounter_ids)", deleted, transaction);

            this.Connection.Execute("DELETE FROM hunt_train_marks WHERE encounter_id IN @encounter_ids", deleted, transaction);

            this.Connection.Execute("DELETE FROM hunt_train_teleports WHERE encounter_id IN @encounter_ids", deleted, transaction);
            this.Connection.Execute("DELETE FROM fate_marks WHERE encounter_id IN @encounter_ids", deleted, transaction);
            this.Connection.Execute("DELETE FROM treasure_summons WHERE encounter_id IN @encounter_ids", deleted, transaction);
            this.Connection.Execute("UPDATE players SET pinned_encounter_id = NULL WHERE pinned_encounter_id IN @encounter_ids", deleted, transaction);

            this.Connection.Execute("DELETE FROM encounter_events WHERE encounter_id IN @encounter_ids", deleted, transaction);

            const string unseeDeletedEncountersSql = @"UPDATE players SET
                    seen_count = MAX(0, seen_count - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.zone_visit = 0 AND e.interaction = 0)),
                    overworld_seen_count = MAX(0, overworld_seen_count
                        - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.zone_visit = 1
                             AND NOT EXISTS (SELECT 1 FROM player_encounters kept JOIN encounters met ON met.id = kept.encounter_id WHERE kept.player_id = players.id AND met.interaction = 1 AND met.id NOT IN @encounter_ids
                                             AND met.territory_type_id = e.territory_type_id AND met.created >= e.created AND (e.ended = 0 OR met.created <= e.ended)))
                        - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.interaction = 1
                             AND NOT EXISTS (SELECT 1 FROM player_encounters passed JOIN encounters visit ON visit.id = passed.encounter_id WHERE passed.player_id = players.id AND visit.zone_visit = 1
                                             AND visit.territory_type_id = e.territory_type_id AND e.created >= visit.created AND (visit.ended = 0 OR e.created <= visit.ended))))
                WHERE id IN (SELECT player_id FROM player_encounters WHERE encounter_id IN @encounter_ids)";
            this.Connection.Execute(unseeDeletedEncountersSql, deleted, transaction);

            this.Connection.Execute("DELETE FROM interactions WHERE encounter_id IN @encounter_ids", deleted, transaction);

            this.Connection.Execute("DELETE FROM player_encounters WHERE encounter_id IN @encounter_ids", deleted, transaction);

            this.Connection.Execute("DELETE FROM encounters WHERE id IN @encounter_ids", deleted, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, $"Failed to delete encounters and their relations for encounters {string.Join(", ", encounter_ids)}.");
            return false;
        }
    }

    #endregion

    #region Nested Classes

    private sealed class EncounterMemoryDTO
    {
        #region Properties

        public int? Rating { get; set; }

        public string? Notes { get; set; }

        #endregion
    }

    private sealed class LongestPullDTO
    {
        #region Properties

        public int? Number { get; set; }

        public long Milliseconds { get; set; }

        public long BossNameId { get; set; }

        public int HpTenths { get; set; }

        #endregion
    }

    #endregion
}
