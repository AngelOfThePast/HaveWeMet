using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class EncounterEventRepository : BaseRepository
{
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

    private sealed class EventRow
    {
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

        public EncounterEvent ToEvent() => new()
        {
            Id = Id,
            EncounterId = EncounterId,
            Type = Type,
            GameId = GameId,
            Started = Started,
            Ended = Ended,
            PlayerCount = PlayerCount,
            YourJobIds = IdListFormat.Parse(YourJobIdsText),
            YourJobPairs = JobPairFormat.Parse(YourJobPairsText),
            YourDeaths = YourDeaths,
            Cleared = Cleared,
            Wiped = Wiped,
        };
    }

    public EncounterEventRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    public int CreateEvent(int encounterId, EncounterEventType type, uint gameId, long started, int? yourDeaths)
    {
        const string sql = @"
            INSERT INTO encounter_events (encounter_id, event_type, game_id, started, your_deaths)
            VALUES (@encounter_id, @event_type, @game_id, @started, @your_deaths)
            RETURNING id";
        try
        {
            return Connection.ExecuteScalar<int>(sql, new { encounter_id = encounterId, event_type = (int)type, game_id = (long)gameId, started, your_deaths = yourDeaths });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to create event {type} {gameId} for encounter {encounterId}.");
            return 0;
        }
    }

    public void EndEvent(int eventId, long ended) =>
        Run("UPDATE encounter_events SET ended = @ended WHERE id = @id", new { id = eventId, ended }, $"end event {eventId}");

    public void SetYourJobPairs(int eventId, IEnumerable<JobPair> pairs) =>
        Run("UPDATE encounter_events SET your_job_pairs = @your_job_pairs WHERE id = @id", new { id = eventId, your_job_pairs = JobPairFormat.Join(pairs) }, $"set your job pairs on event {eventId}");

    public void AddJobPair(int eventId, int playerId, JobPair pair) =>
        Run($"UPDATE encounter_event_players SET {JobPairFormat.Append("job_pairs")} WHERE event_id = @event_id AND player_id = @player_id AND {JobPairFormat.IsNew("job_pairs")}",
            new { event_id = eventId, player_id = playerId, pair = JobPairFormat.Format(pair) }, $"add job pair {JobPairFormat.Format(pair)} to player {playerId} in event {eventId}");

    public void ReopenEvent(int eventId) =>
        Run("UPDATE encounter_events SET ended = 0 WHERE id = @id", new { id = eventId }, $"reopen event {eventId}");

    public void MoveToEncounter(int fromEncounterId, int intoEncounterId) =>
        Run("UPDATE encounter_events SET encounter_id = @into_id WHERE encounter_id = @from_id", new { from_id = fromEncounterId, into_id = intoEncounterId }, $"move events from encounter {fromEncounterId} to {intoEncounterId}");

    public void DeleteEvent(int eventId) =>
        Run("DELETE FROM encounter_event_players WHERE event_id = @id; DELETE FROM encounter_events WHERE id = @id;", new { id = eventId }, $"delete event {eventId}");

    public void MarkCleared(int eventId) => SetCleared(eventId, true);

    public void SetCleared(int eventId, bool cleared) =>
        Run("UPDATE encounter_events SET cleared = @cleared WHERE id = @id", new { id = eventId, cleared }, $"set event {eventId} cleared to {cleared}");

    public void MarkWiped(int eventId) =>
        Run("UPDATE encounter_events SET wiped = 1 WHERE id = @id", new { id = eventId }, $"mark event {eventId} wiped");

    public void SetYourJobs(int eventId, IEnumerable<uint> jobIds) =>
        Run("UPDATE encounter_events SET your_job_ids = @your_job_ids WHERE id = @id", new { id = eventId, your_job_ids = IdListFormat.Join(jobIds) }, $"set your jobs on event {eventId}");

    public void AddPlayers(int eventId, IEnumerable<(int PlayerId, uint JobId)> players, int? deaths)
    {
        const string sql = "INSERT OR IGNORE INTO encounter_event_players (event_id, player_id, job_id, deaths) VALUES (@event_id, @player_id, @job_id, @deaths)";
        var rows = players.Select(player => new { event_id = eventId, player_id = player.PlayerId, job_id = (int)player.JobId, deaths }).ToList();
        if (rows.Count == 0)
            return;

        Run(sql, rows, $"add players to event {eventId}");
    }

    public void AddJob(int eventId, int playerId, uint jobId) =>
        Run($"UPDATE encounter_event_players SET {JobListSql.Append} WHERE event_id = @event_id AND player_id = @player_id AND {JobListSql.IsNew}", new { event_id = eventId, player_id = playerId, job = (int)jobId }, $"add job {jobId} to player {playerId} in event {eventId}");

    public void AddDeath(int eventId, int playerId) =>
        Run("UPDATE encounter_event_players SET deaths = COALESCE(deaths, 0) + 1 WHERE event_id = @event_id AND player_id = @player_id", new { event_id = eventId, player_id = playerId }, $"add a death to player {playerId} in event {eventId}");

    public void SetInParty(int eventId, int playerId) =>
        Run("UPDATE encounter_event_players SET in_party = 1 WHERE event_id = @event_id AND player_id = @player_id", new { event_id = eventId, player_id = playerId }, $"mark player {playerId} as in your party in event {eventId}");

    public void AddYourDeath(int eventId) =>
        Run("UPDATE encounter_events SET your_deaths = COALESCE(your_deaths, 0) + 1 WHERE id = @id", new { id = eventId }, $"add your death to event {eventId}");

    public List<EncounterEvent> GetEvents(int encounterId) =>
        QueryEvents("encounter_id = @encounter_id", new { encounter_id = encounterId }, $"events for encounter {encounterId}");

    public List<EncounterEvent> GetEventsWithPlayer(EncounterEventType type, int playerId) =>
        QueryEvents("event_type = @event_type AND id IN (SELECT event_id FROM encounter_event_players WHERE player_id = @player_id)", new { event_type = (int)type, player_id = playerId }, $"{type} events with player {playerId}");

    public List<EncounterEvent> GetEventsInEncounters(EncounterEventType type, IEnumerable<int> encounterIds) =>
        QueryEvents("event_type = @event_type AND encounter_id IN @encounter_ids", new { event_type = (int)type, encounter_ids = encounterIds.ToList() }, $"{type} events in encounters");

    private List<EncounterEvent> QueryEvents(string where, object parameters, string description)
    {
        try
        {
            return Connection.Query<EventRow>($"{SelectEvents} WHERE {where} ORDER BY started", parameters).Select(row => row.ToEvent()).ToList();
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
            return Connection.Query<(long ContentId, int Count)>(sql, new { event_type = (int)type }).ToDictionary(row => (ulong)row.ContentId, row => row.Count);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to count {type} events by character.");
            return [];
        }
    }

    public Dictionary<int, int> GetEventCountsByPlayer(EncounterEventType type, ulong contentId)
    {
        const string sql = @"
            SELECT encounter_event_players.player_id, COUNT(*)
            FROM encounter_event_players
            JOIN encounter_events ON encounter_events.id = encounter_event_players.event_id
            JOIN encounters ON encounters.id = encounter_events.encounter_id
            WHERE encounter_events.event_type = @event_type AND encounters.your_content_id = @content_id
            GROUP BY encounter_event_players.player_id";
        try
        {
            return Connection.Query<(int PlayerId, int Count)>(sql, new { event_type = (int)type, content_id = (long)contentId }).ToDictionary(row => row.PlayerId, row => row.Count);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to count {type} events by player for character {contentId}.");
            return [];
        }
    }

    public List<EventJobs<int>> GetPlayerJobsInEvents(IReadOnlyCollection<EncounterEventType> types, int? playerId = null)
    {
        const string sql = @"
            SELECT encounter_event_players.player_id, encounter_events.encounter_id, encounter_event_players.job_id, encounter_event_players.job_ids, encounter_events.started
            FROM encounter_event_players
            JOIN encounter_events ON encounter_events.id = encounter_event_players.event_id
            WHERE encounter_events.event_type IN @event_types AND (@player_id IS NULL OR encounter_event_players.player_id = @player_id)";
        try
        {
            return Connection.Query<(int PlayerId, int EncounterId, uint JobId, string JobIds, long Started)>(sql, new { event_types = EventTypeIds(types), player_id = playerId })
                .Select(row => new EventJobs<int>(row.PlayerId, row.EncounterId, new EncounterEventPlayer(row.PlayerId, row.JobId, null, IdListFormat.Parse(row.JobIds), []).AllJobIds.ToList(), row.Started))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player jobs in {string.Join(", ", types)} events.");
            return [];
        }
    }

    public List<EventJobs<ulong>> GetYourJobsInEvents(IReadOnlyCollection<EncounterEventType> types, ulong? contentId = null)
    {
        const string sql = @"
            SELECT encounters.your_content_id, encounter_events.encounter_id, encounter_events.your_job_ids, encounter_events.started
            FROM encounter_events
            JOIN encounters ON encounters.id = encounter_events.encounter_id
            WHERE encounter_events.event_type IN @event_types AND encounters.your_content_id IS NOT NULL AND (@content_id IS NULL OR encounters.your_content_id = @content_id)";
        try
        {
            return Connection.Query<(long ContentId, int EncounterId, string JobIds, long Started)>(sql, new { event_types = EventTypeIds(types), content_id = (long?)contentId })
                .Select(row => new EventJobs<ulong>((ulong)row.ContentId, row.EncounterId, IdListFormat.Parse(row.JobIds), row.Started))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get your jobs in {string.Join(", ", types)} events.");
            return [];
        }
    }

    private static List<int> EventTypeIds(IReadOnlyCollection<EncounterEventType> types) => types.Select(type => (int)type).ToList();

    public List<(EncounterEventType Type, uint GameId)> GetEventKeys()
    {
        try
        {
            return Connection.Query<(EncounterEventType, uint)>("SELECT DISTINCT event_type, game_id FROM encounter_events").ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get event keys.");
            return [];
        }
    }

    public List<EncounterEventPlayer> GetPlayers(int eventId)
    {
        try
        {
            return Connection.Query<(int, uint, int?, string, string, int)>("SELECT player_id, job_id, deaths, job_ids, job_pairs, in_party FROM encounter_event_players WHERE event_id = @event_id", new { event_id = eventId })
                .Select(row => new EncounterEventPlayer(row.Item1, row.Item2, row.Item3, IdListFormat.Parse(row.Item4), JobPairFormat.Parse(row.Item5), row.Item6 != 0))
                .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get players for event {eventId}.");
            return [];
        }
    }

    public void DeleteByPlayerId(int playerId) =>
        Run("DELETE FROM encounter_event_players WHERE player_id = @player_id", new { player_id = playerId }, $"delete event players for player {playerId}");

    public void UpdatePlayerId(int originalPlayerId, int newPlayerId)
    {
        const string sql = @"
            UPDATE OR IGNORE encounter_event_players SET player_id = @newPlayerId WHERE player_id = @originalPlayerId;
            DELETE FROM encounter_event_players WHERE player_id = @originalPlayerId;";
        Run(sql, new { originalPlayerId, newPlayerId }, $"move event players from {originalPlayerId} to {newPlayerId}");
    }

    private void Run(string sql, object parameters, string description)
    {
        try
        {
            Connection.Execute(sql, parameters);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {description}.");
        }
    }
}
