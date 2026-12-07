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
               (SELECT COUNT(*) FROM encounter_event_players WHERE event_id = encounter_events.id) AS PlayerCount
        FROM encounter_events";

    public EncounterEventRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    public int CreateEvent(int encounterId, EncounterEventType type, uint gameId, long started)
    {
        const string sql = @"
            INSERT INTO encounter_events (encounter_id, event_type, game_id, started)
            VALUES (@encounter_id, @event_type, @game_id, @started)
            RETURNING id";
        try
        {
            return Connection.ExecuteScalar<int>(sql, new { encounter_id = encounterId, event_type = (int)type, game_id = (long)gameId, started });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to create event {type} {gameId} for encounter {encounterId}.");
            return 0;
        }
    }

    public void EndEvent(int eventId, long ended) =>
        Run("UPDATE encounter_events SET ended = @ended WHERE id = @id", new { id = eventId, ended }, $"end event {eventId}");

    public void AddPlayers(int eventId, IEnumerable<int> playerIds)
    {
        const string sql = "INSERT OR IGNORE INTO encounter_event_players (event_id, player_id) VALUES (@event_id, @player_id)";
        var rows = playerIds.Select(playerId => new { event_id = eventId, player_id = playerId }).ToList();
        if (rows.Count == 0)
            return;

        Run(sql, rows, $"add players to event {eventId}");
    }

    public List<EncounterEvent> GetEvents(int encounterId)
    {
        try
        {
            return Connection.Query<EncounterEvent>($"{SelectEvents} WHERE encounter_id = @encounter_id ORDER BY started", new { encounter_id = encounterId }).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get events for encounter {encounterId}.");
            return [];
        }
    }

    public List<int> GetPlayerIds(int eventId)
    {
        try
        {
            return Connection.Query<int>("SELECT player_id FROM encounter_event_players WHERE event_id = @event_id", new { event_id = eventId }).ToList();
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
