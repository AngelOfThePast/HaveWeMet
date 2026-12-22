using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class EncounterRepository : BaseRepository
{
    #region Constructors

    public EncounterRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public Encounter? GetOpenEncounter()
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.GetOpenEncounter()");
        try
        {
            const string sql = @"
                                SELECT *
                                FROM encounters
                                WHERE ended = 0
                                ORDER BY created DESC
                                LIMIT 1";
            var openEncounterDTO = this.Connection.QueryFirstOrDefault<EncounterDTO>(sql);
            return openEncounterDTO == null ? null : this.Mapper.Map<Encounter>(openEncounterDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get open encounter where ended is 0.");
            return null;
        }
    }

    public Encounter? GetLatestEncounter()
    {
        try
        {
            var latestEncounterDTO = this.Connection.QueryFirstOrDefault<EncounterDTO>("SELECT * FROM encounters WHERE interaction = 0 ORDER BY MAX(ended, created) DESC, id DESC LIMIT 1");
            return latestEncounterDTO == null ? null : this.Mapper.Map<Encounter>(latestEncounterDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get the latest encounter.");
            return null;
        }
    }

    public List<Encounter>? GetAllEncounters()
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.GetAllEncounters()");
        try
        {
            const string sql = @"
                                    SELECT *
                                    FROM encounters
                                    ORDER BY created DESC";
            var encounterDTOs = this.Connection.Query<EncounterDTO>(sql).AsList();
            return this.Mapper.Map<List<Encounter>>(encounterDTOs);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all encounters.");
            return null;
        }
    }

    public List<CharacterEncounterDTO> GetCharacterEncounters()
    {
        try
        {
            const string sql = @"SELECT your_content_id AS content_id, your_jobs AS your_jobs, territory_type_id AS territory_type_id,
                                        COUNT(*) AS count, MAX(created) AS last_played
                                 FROM encounters
                                 WHERE your_content_id IS NOT NULL
                                 GROUP BY your_content_id, your_jobs, territory_type_id";
            return this.Connection.Query<CharacterEncounterDTO>(sql).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to read encounters by character.");
            return [];
        }
    }

    public List<Encounter> GetEncountersForCharacter(ulong content_id)
    {
        try
        {
            const string sql = "SELECT * FROM encounters WHERE your_content_id = @content_id ORDER BY created DESC";
            var encounterDTOs = this.Connection.Query<EncounterDTO>(sql, new { content_id = (long)content_id }).AsList();
            return this.Mapper.Map<List<Encounter>>(encounterDTOs);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get encounters for character {content_id}.");
            return [];
        }
    }

    public List<Encounter>? GetAllOpenEncounters()
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.GetAllOpenEncounters()");
        try
        {
            const string sql = @"
                                SELECT *
                                FROM encounters
                                WHERE ended = 0
                                ORDER BY created DESC";
            var encounterDTOs = this.Connection.Query<EncounterDTO>(sql).AsList();
            return this.Mapper.Map<List<Encounter>>(encounterDTOs);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all open encounters where ended is 0.");
            return null;
        }
    }

    public List<EncounterListItemDTO> GetEncounterListItems()
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.GetEncounterListItems()");
        try
        {
            const string sql = @"SELECT e.id AS id, e.created AS created, e.territory_type_id AS territory_type_id, e.cleared AS cleared, e.ranked AS ranked, e.hunt_train AS hunt_train, e.hunt_label AS hunt_label, e.fate_farm AS fate_farm, e.zone_visit AS zone_visit, e.interaction AS interaction, e.ward AS ward, e.world_id AS world_id, e.ended AS ended, e.your_content_id AS your_content_id, e.session_started AS session_started,
                                        EXISTS (SELECT 1 FROM player_encounters pe WHERE pe.encounter_id = e.id) AS has_players
                                 FROM encounters e
                                 ORDER BY e.created DESC";
            return this.Connection.Query<EncounterListItemDTO>(sql).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get encounter list rows.");
            return [];
        }
    }

    public List<FarmRunDTO> GetFarmRuns()
    {
        try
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
            return this.Connection.Query<FarmRunDTO>(sql, new { leaderMarker = $"%,{(int)EncounterMarker.PartyFinderLeader},%" }).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get farm runs.");
            return [];
        }
    }

    public void SetRating(int encounter_id, EncounterRating rating)
    {
        Run($"save the rating of encounter {encounter_id}", () => this.Connection.Execute("UPDATE encounters SET rating = @rating WHERE id = @id", new { id = encounter_id, rating = rating == EncounterRating.None ? (int?)null : (int)rating }));
    }

    public void SetNotes(int encounter_id, string notes)
    {
        Run($"save the notes of encounter {encounter_id}", () => this.Connection.Execute("UPDATE encounters SET notes = @notes WHERE id = @id", new { id = encounter_id, notes = notes.Length == 0 ? null : notes }));
    }

    public (EncounterRating Rating, string Notes) GetMemory(int encounter_id)
    {
        try
        {
            var savedMemory = this.Connection.QueryFirstOrDefault<EncounterMemoryDTO>("SELECT rating AS Rating, notes AS Notes FROM encounters WHERE id = @id", new { id = encounter_id });
            return ((EncounterRating)(savedMemory?.Rating ?? 0), savedMemory?.Notes ?? string.Empty);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to load the notes of encounter {encounter_id}.");
            return (EncounterRating.None, string.Empty);
        }
    }

    public Dictionary<int, EncounterRating> GetRatings()
    {
        try
        {
            return this.Connection.Query<(int Id, int Rating)>("SELECT id, rating FROM encounters WHERE rating IS NOT NULL")
                .ToDictionary(r => r.Id, r => (EncounterRating)r.Rating);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to load encounter ratings.");
            return [];
        }
    }

    public bool SetPinnedRun(int player_id, int? encounter_id)
    {
        try
        {
            this.Connection.Execute("UPDATE players SET pinned_encounter_id = @encounterId WHERE id = @playerId", new { playerId = player_id, encounterId = encounter_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to pin encounter {encounter_id} for player {player_id}.");
            return false;
        }
    }

    public Dictionary<int, int> GetPinnedRuns()
    {
        try
        {
            return this.Connection.Query<(int PlayerId, int EncounterId)>("SELECT id, pinned_encounter_id FROM players WHERE pinned_encounter_id IS NOT NULL")
                .ToDictionary(r => r.PlayerId, r => r.EncounterId);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to load pinned runs.");
            return [];
        }
    }

    private static void Run(string description, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {description}.");
        }
    }

    public void KeepLongestPull(int encounter_id, LongestPull pull)
    {
        try
        {
            const string sql = @"UPDATE encounters SET longest_pull_number = @number, longest_pull_ms = @ms, longest_pull_boss = @boss, longest_pull_hp = @hp
                                 WHERE id = @id AND (longest_pull_ms IS NULL OR longest_pull_ms < @ms)";
            this.Connection.Execute(sql, new { id = encounter_id, number = pull.Number, ms = pull.Milliseconds, boss = (long)pull.BossNameId, hp = pull.HpTenths });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to save the longest pull for encounter {encounter_id}.");
        }
    }

    public LongestPull? GetLongestPull(int encounter_id)
    {
        try
        {
            const string sql = "SELECT longest_pull_number AS Number, longest_pull_ms AS Milliseconds, longest_pull_boss AS BossNameId, longest_pull_hp AS HpTenths FROM encounters WHERE id = @id AND longest_pull_ms IS NOT NULL";
            return this.Connection.Query<LongestPullDTO>(sql, new { id = encounter_id }).Select(r => new LongestPull(r.Number, r.Milliseconds, (uint)r.BossNameId, r.HpTenths))
                                                                                        .FirstOrDefault();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get the longest pull for encounter {encounter_id}.");
            return null;
        }
    }

    public List<int> GetEmptyZoneVisitIds()
    {
        try
        {
            return this.Connection.Query<int>("SELECT e.id FROM encounters e WHERE e.zone_visit = 1 AND e.ended <> 0 AND NOT EXISTS (SELECT 1 FROM player_encounters pe WHERE pe.encounter_id = e.id)").ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to list empty zone visits.");
            return [];
        }
    }

    public long? LatestSessionSince(long since)
    {
        try
        {
            const string sql = @"SELECT session_started FROM encounters
                                 WHERE session_started IS NOT NULL AND (ended = 0 OR ended >= @since)
                                 ORDER BY created DESC LIMIT 1";
            return this.Connection.QueryFirstOrDefault<long?>(sql, new { since });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to find the latest login session.");
            return null;
        }
    }

    public bool SetCleared(int encounter_id, bool is_cleared)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterRepository.SetCleared(): {encounter_id}, {is_cleared}");
        try
        {
            const string sql = "UPDATE encounters SET cleared = @cleared, updated = @updated WHERE id = @id";
            this.Connection.Execute(sql, new { id = encounter_id, cleared = is_cleared ? 1 : 0, updated = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to set cleared state for encounter {encounter_id}.");
            return false;
        }
    }

    public bool UpdateEncounter(Encounter changed_encounter)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterRepository.UpdateEncounter(), encounter: {changed_encounter.Id}");
        try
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
            this.Connection.Execute(sql, changedEncounterDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to update encounter.", changed_encounter);
            return false;
        }
    }

    public Encounter? GetEncounter(int encounter_id)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterRepository.GetEncounter(), encounterId: {encounter_id}");
        try
        {
            const string sql = @"
                                SELECT *
                                FROM encounters
                                WHERE id = @id";
            var savedEncounterDTO = this.Connection.QueryFirstOrDefault<EncounterDTO>(sql, new { id = encounter_id });
            return savedEncounterDTO == null ? null : this.Mapper.Map<Encounter>(savedEncounterDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get encounter by id {encounter_id}.");
            return null;
        }
    }

    public int CreateEncounter(Encounter new_encounter)
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.CreateEncounter()");
        try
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
            return this.Connection.ExecuteScalar<int>(insertSql, newEncounterDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create and retrieve encounter based on created date.", new_encounter);
            return 0;
        }
    }

    public bool CreateEncounters(IEnumerable<Encounter> encounters)
    {
        Plugin.PluginLog.Verbose("Entering EncounterRepository.CreateEncounters()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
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
                    ranked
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
                    @ranked
                )";

            var encounterDTOs = encounters.Select(this.Mapper.Map<EncounterDTO>)
                                          .ToList();
            this.Connection.Execute(sql, encounterDTOs, transaction);
            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to insert encounters batch.");
            transaction.Rollback();
            return false;
        }
    }

    public Dictionary<int, List<int>> GetEncounterIdsByPlayer()
    {
        return this.Connection
            .Query<(int PlayerId, int EncounterId)>("SELECT player_id, encounter_id FROM player_encounters")
            .GroupBy(p => p.PlayerId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.EncounterId)
                                            .ToList());
    }

    public bool DeleteEncountersWithRelations(List<int> current_batch)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterRepository.DeleteEncountersWithRelations(): {string.Join(", ", current_batch)}");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string unlinkDeepDungeonSavesSql = "UPDATE deep_dungeon_saves SET encounter_id = NULL WHERE encounter_id IN @encounter_ids";
            this.Connection.Execute(unlinkDeepDungeonSavesSql, new { encounter_ids = current_batch }, transaction);

            const string deleteEventPlayersSql = "DELETE FROM encounter_event_players WHERE event_id IN (SELECT id FROM encounter_events WHERE encounter_id IN @encounter_ids)";
            this.Connection.Execute(deleteEventPlayersSql, new { encounter_ids = current_batch }, transaction);

            const string deleteHuntTrainMarksSql = "DELETE FROM hunt_train_marks WHERE encounter_id IN @encounter_ids";
            this.Connection.Execute(deleteHuntTrainMarksSql, new { encounter_ids = current_batch }, transaction);

            this.Connection.Execute("DELETE FROM hunt_train_teleports WHERE encounter_id IN @encounter_ids", new { encounter_ids = current_batch }, transaction);
            this.Connection.Execute("DELETE FROM fate_marks WHERE encounter_id IN @encounter_ids", new { encounter_ids = current_batch }, transaction);
            this.Connection.Execute("DELETE FROM treasure_summons WHERE encounter_id IN @encounter_ids", new { encounter_ids = current_batch }, transaction);
            this.Connection.Execute("UPDATE players SET pinned_encounter_id = NULL WHERE pinned_encounter_id IN @encounter_ids", new { encounter_ids = current_batch }, transaction);

            const string deleteEventsSql = "DELETE FROM encounter_events WHERE encounter_id IN @encounter_ids";
            this.Connection.Execute(deleteEventsSql, new { encounter_ids = current_batch }, transaction);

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
            this.Connection.Execute(unseeDeletedEncountersSql, new { encounter_ids = current_batch }, transaction);

            this.Connection.Execute("DELETE FROM interactions WHERE encounter_id IN @encounter_ids", new { encounter_ids = current_batch }, transaction);

            const string deletePlayerEncountersSql = "DELETE FROM player_encounters WHERE encounter_id IN @encounter_ids";
            this.Connection.Execute(deletePlayerEncountersSql, new { encounter_ids = current_batch }, transaction);

            const string deleteEncountersSql = "DELETE FROM encounters WHERE id IN @encounter_ids";
            this.Connection.Execute(deleteEncountersSql, new { encounter_ids = current_batch }, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, $"Failed to delete encounters and their relations for EncounterIDs {string.Join(", ", current_batch)}.");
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
