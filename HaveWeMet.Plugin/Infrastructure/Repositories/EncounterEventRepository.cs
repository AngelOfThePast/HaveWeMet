using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class EncounterEventRepository : BaseRepository
{
    #region Fields

    private const string SelectEvents = @"
        SELECT encounter_events.id AS Id,
               encounter_events.encounter_id AS EncounterId,
               encounter_events.event_type AS Type,
               encounter_events.game_id AS GameId,
               encounter_events.started AS Started,
               encounter_events.ended AS Ended,
               (SELECT COUNT(*) FROM encounter_event_players WHERE event_id = encounter_events.id) AS PlayerCount,
               encounter_events.your_job_ids AS YourJobIdsText,
               encounter_events.your_job_pairs AS YourJobPairsText,
               encounter_events.your_deaths AS YourDeaths,
               encounter_events.cleared AS Cleared,
               encounter_events.wiped AS Wiped
        FROM encounter_events";

    #endregion

    #region Constructors

    public EncounterEventRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int CreateEvent(int encounter_id, EncounterEventType type, uint game_id, long started, int? your_deaths)
    {
        const string sql = @"
            INSERT INTO encounter_events (encounter_id, event_type, game_id, started, your_deaths)
            VALUES (@encounter_id, @event_type, @game_id, @started, @your_deaths)
            RETURNING id";
        try
        {
            return this.Connection.ExecuteScalar<int>(sql, new { encounter_id = encounter_id, event_type = (int)type, game_id = (long)game_id, started, your_deaths = your_deaths });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to create event {type} {game_id} for encounter {encounter_id}.");
            return 0;
        }
    }

    public void EndEvent(int event_id, long ended)
    {
        this.Run("UPDATE encounter_events SET ended = @ended WHERE id = @id", new { id = event_id, ended }, $"end event {event_id}");
    }

    public void SetYourJobPairs(int event_id, IEnumerable<JobPair> pairs)
    {
        this.Run("UPDATE encounter_events SET your_job_pairs = @your_job_pairs WHERE id = @id", new { id = event_id, your_job_pairs = JobPairFormat.Join(pairs) }, $"set your job pairs on event {event_id}");
    }

    public void AddJobPair(int event_id, int player_id, JobPair pair)
    {
        this.Run($"UPDATE encounter_event_players SET {JobPairFormat.Append("job_pairs")} WHERE event_id = @event_id AND player_id = @player_id AND {JobPairFormat.IsNew("job_pairs")}",
            new { event_id = event_id, player_id = player_id, pair = JobPairFormat.Format(pair) }, $"add job pair {JobPairFormat.Format(pair)} to player {player_id} in event {event_id}");
    }

    public void ReopenEvent(int event_id)
    {
        this.Run("UPDATE encounter_events SET ended = 0 WHERE id = @id", new { id = event_id }, $"reopen event {event_id}");
    }

    public void MoveToEncounter(int from_encounter_id, int into_encounter_id)
    {
        this.Run("UPDATE encounter_events SET encounter_id = @into_id WHERE encounter_id = @from_id", new { from_id = from_encounter_id, into_id = into_encounter_id }, $"move events from encounter {from_encounter_id} to {into_encounter_id}");
    }

    public void DeleteEvent(int event_id)
    {
        this.Run("DELETE FROM encounter_event_players WHERE event_id = @id; DELETE FROM encounter_events WHERE id = @id;", new { id = event_id }, $"delete event {event_id}");
    }

    public void MarkCleared(int event_id)
    {
        this.SetCleared(event_id, true);
    }

    public void SetCleared(int event_id, bool is_cleared)
    {
        this.Run("UPDATE encounter_events SET cleared = @cleared WHERE id = @id", new { id = event_id, cleared = is_cleared }, $"set event {event_id} cleared to {is_cleared}");
    }

    public void MarkWiped(int event_id)
    {
        this.Run("UPDATE encounter_events SET wiped = 1 WHERE id = @id", new { id = event_id }, $"mark event {event_id} wiped");
    }

    public void SetYourJobs(int event_id, IEnumerable<uint> job_ids)
    {
        this.Run("UPDATE encounter_events SET your_job_ids = @your_job_ids WHERE id = @id", new { id = event_id, your_job_ids = IdListFormat.Join(job_ids) }, $"set your jobs on event {event_id}");
    }

    public void AddPlayers(int event_id, IEnumerable<(int PlayerId, uint JobId)> players, int? deaths)
    {
        const string sql = "INSERT OR IGNORE INTO encounter_event_players (event_id, player_id, job_id, deaths) VALUES (@event_id, @player_id, @job_id, @deaths)";
        var eventPlayers = players.Select(p => new { event_id = event_id, player_id = p.PlayerId, job_id = (int)p.JobId, deaths })
                                  .ToList();
        if (eventPlayers.Count == 0)
        {
            return;
        }

        this.Run(sql, eventPlayers, $"add players to event {event_id}");
    }

    public void AddJob(int event_id, int player_id, uint job_id)
    {
        this.Run($"UPDATE encounter_event_players SET {JobListSql.Append} WHERE event_id = @event_id AND player_id = @player_id AND {JobListSql.IsNew}", new { event_id = event_id, player_id = player_id, job = (int)job_id }, $"add job {job_id} to player {player_id} in event {event_id}");
    }

    public void AddDeath(int event_id, int player_id)
    {
        this.Run("UPDATE encounter_event_players SET deaths = COALESCE(deaths, 0) + 1 WHERE event_id = @event_id AND player_id = @player_id", new { event_id = event_id, player_id = player_id }, $"add a death to player {player_id} in event {event_id}");
    }

    public void SetInParty(int event_id, int player_id)
    {
        this.Run("UPDATE encounter_event_players SET in_party = 1 WHERE event_id = @event_id AND player_id = @player_id", new { event_id = event_id, player_id = player_id }, $"mark player {player_id} as in your party in event {event_id}");
    }

    public void AddYourDeath(int event_id)
    {
        this.Run("UPDATE encounter_events SET your_deaths = COALESCE(your_deaths, 0) + 1 WHERE id = @id", new { id = event_id }, $"add your death to event {event_id}");
    }

    public List<EncounterEvent> GetEvents(int encounter_id)
    {
        return this.QueryEvents("encounter_id = @encounter_id", new { encounter_id = encounter_id }, $"events for encounter {encounter_id}");
    }

    public List<EncounterEvent> GetEventsWithPlayer(EncounterEventType type, int player_id)
    {
        return this.QueryEvents("event_type = @event_type AND id IN (SELECT event_id FROM encounter_event_players WHERE player_id = @player_id)", new { event_type = (int)type, player_id = player_id }, $"{type} events with player {player_id}");
    }

    public List<EncounterEvent> GetEventsInEncounters(EncounterEventType type, IEnumerable<int> encounter_ids)
    {
        return this.QueryEvents("event_type = @event_type AND encounter_id IN @encounter_ids", new { event_type = (int)type, encounter_ids = encounter_ids.ToList() }, $"{type} events in encounters");
    }

    private List<EncounterEvent> QueryEvents(string condition, object parameters, string description)
    {
        try
        {
            return this.Connection.Query<EncounterEventDTO>($"{SelectEvents} WHERE {condition} ORDER BY started", parameters).Select(r => r.ToEvent())
                                                                                                                             .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get {description}.");
            return [];
        }
    }

    public Dictionary<ulong, int> GetEventCountsByCharacter(EncounterEventType type)
    {
        const string sql = @"
            SELECT encounters.your_content_id, COUNT(*)
            FROM encounter_events
            JOIN encounters ON encounters.id = encounter_events.encounter_id
            WHERE encounter_events.event_type = @event_type AND encounters.your_content_id IS NOT NULL
            GROUP BY encounters.your_content_id";
        try
        {
            return this.Connection.Query<(long ContentId, int Count)>(sql, new { event_type = (int)type }).ToDictionary(r => (ulong)r.ContentId, r => r.Count);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to count {type} events by character.");
            return [];
        }
    }

    public List<EventJobs<int>> GetPlayerJobsInEvents(IReadOnlyCollection<EncounterEventType> types, int? player_id = null)
    {
        const string sql = @"
            SELECT encounter_event_players.player_id, encounter_events.encounter_id, encounter_event_players.job_id, encounter_event_players.job_ids, encounter_events.started
            FROM encounter_event_players
            JOIN encounter_events ON encounter_events.id = encounter_event_players.event_id
            WHERE encounter_events.event_type IN @event_types AND (@player_id IS NULL OR encounter_event_players.player_id = @player_id)";
        try
        {
            return this.Connection.Query<(int PlayerId, int EncounterId, uint JobId, string JobIds, long Started)>(sql, new { event_types = EventTypeIds(types), player_id = player_id })
                .Select(r => new EventJobs<int>(r.PlayerId, r.EncounterId, new EncounterEventPlayer(r.PlayerId, r.JobId, null, IdListFormat.Parse(r.JobIds), []).AllJobIds.ToList(), r.Started))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player jobs in {string.Join(", ", types)} events.");
            return [];
        }
    }

    public List<EventJobs<ulong>> GetYourJobsInEvents(IReadOnlyCollection<EncounterEventType> types, ulong? content_id = null)
    {
        const string sql = @"
            SELECT encounters.your_content_id, encounter_events.encounter_id, encounter_events.your_job_ids, encounter_events.started
            FROM encounter_events
            JOIN encounters ON encounters.id = encounter_events.encounter_id
            WHERE encounter_events.event_type IN @event_types AND encounters.your_content_id IS NOT NULL AND (@content_id IS NULL OR encounters.your_content_id = @content_id)";
        try
        {
            return this.Connection.Query<(long ContentId, int EncounterId, string JobIds, long Started)>(sql, new { event_types = EventTypeIds(types), content_id = (long?)content_id })
                .Select(r => new EventJobs<ulong>((ulong)r.ContentId, r.EncounterId, IdListFormat.Parse(r.JobIds), r.Started))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get your jobs in {string.Join(", ", types)} events.");
            return [];
        }
    }

    private static List<int> EventTypeIds(IReadOnlyCollection<EncounterEventType> types)
    {
        return types.Select(t => (int)t)
                    .ToList();
    }

    public List<(EncounterEventType Type, uint GameId)> GetEventKeys()
    {
        try
        {
            return this.Connection.Query<(EncounterEventType, uint)>("SELECT DISTINCT event_type, game_id FROM encounter_events").ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get event keys.");
            return [];
        }
    }

    public List<EncounterEventPlayer> GetPlayers(int event_id)
    {
        try
        {
            return this.Connection.Query<(int, uint, int?, string, string, int)>("SELECT player_id, job_id, deaths, job_ids, job_pairs, in_party FROM encounter_event_players WHERE event_id = @event_id", new { event_id = event_id })
                .Select(r => new EncounterEventPlayer(r.Item1, r.Item2, r.Item3, IdListFormat.Parse(r.Item4), JobPairFormat.Parse(r.Item5), r.Item6 != 0))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get players for event {event_id}.");
            return [];
        }
    }

    public void DeleteByPlayerId(int player_id)
    {
        this.Run("DELETE FROM encounter_event_players WHERE player_id = @player_id", new { player_id = player_id }, $"delete event players for player {player_id}");
    }

    public void UpdatePlayerId(int original_player_id, int new_player_id)
    {
        const string sql = @"
            UPDATE OR IGNORE encounter_event_players SET player_id = @newPlayerId WHERE player_id = @originalPlayerId;
            DELETE FROM encounter_event_players WHERE player_id = @originalPlayerId;";
        this.Run(sql, new { originalPlayerId = original_player_id, newPlayerId = new_player_id }, $"move event players from {original_player_id} to {new_player_id}");
    }

    private void Run(string sql, object parameters, string description)
    {
        try
        {
            this.Connection.Execute(sql, parameters);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {description}.");
        }
    }

    #endregion

    #region Nested Classes

    private sealed class EncounterEventDTO
    {
        #region Properties

        public int Id { get; init; }

        public int EncounterId { get; init; }

        public EncounterEventType Type { get; init; }

        public uint GameId { get; init; }

        public long Started { get; init; }

        public long Ended { get; init; }

        public int PlayerCount { get; init; }

        public string YourJobIdsText { get; init; } = string.Empty;

        public string YourJobPairsText { get; init; } = string.Empty;

        public int? YourDeaths { get; init; }

        public bool Cleared { get; init; }

        public bool Wiped { get; init; }

        #endregion

        #region Methods

        public EncounterEvent ToEvent()
        {
            return new()
            {
                Id = this.Id,
                EncounterId = this.EncounterId,
                Type = this.Type,
                GameId = this.GameId,
                Started = this.Started,
                Ended = this.Ended,
                PlayerCount = this.PlayerCount,
                YourJobIds = IdListFormat.Parse(this.YourJobIdsText),
                YourJobPairs = JobPairFormat.Parse(this.YourJobPairsText),
                YourDeaths = this.YourDeaths,
                Cleared = this.Cleared,
                Wiped = this.Wiped,
            };
        }

        #endregion
    }

    #endregion
}
