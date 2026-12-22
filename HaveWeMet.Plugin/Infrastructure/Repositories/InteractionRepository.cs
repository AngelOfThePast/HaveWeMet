using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class InteractionRepository : BaseRepository
{
    #region Fields

    private const string SelectInteractions = @"SELECT i.id AS Id, i.created AS Created, i.encounter_id AS EncounterId, i.player_id AS PlayerId, i.kind AS Kind, i.emote_id AS EmoteId,
                                                       i.from_you AS FromYou, i.is_message_hidden AS MessageHidden, i.is_untargeted AS Untargeted, i.target_player_id AS TargetPlayerId, e.territory_type_id AS TerritoryId, e.ward AS Ward
                                                FROM interactions i JOIN encounters e ON e.id = i.encounter_id";

    #endregion

    #region Constructors

    public InteractionRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int SaveEmote(Encounter visit, ulong your_content_id, long open_since, int player_id, SeenEmote emote)
    {
        using var transaction = this.Connection.BeginTransaction();
        var encounterId = this.ContinueEncounter(visit, open_since, player_id, emote.At, transaction) ?? this.CreateEncounter(visit, your_content_id, emote.At, transaction);
        this.SaveParticipant(encounterId, player_id, emote, transaction);
        this.CreateEmote(encounterId, player_id, emote, transaction);
        transaction.Commit();
        return encounterId;
    }

    private int? ContinueEncounter(Encounter visit, long open_since, int player_id, long at, IDbTransaction transaction)
    {
        var encounterId = this.FindOpen(visit, open_since, player_id, transaction);
        if (encounterId != null)
        {
            this.Connection.Execute("UPDATE encounters SET ended = MAX(ended, @at), updated = MAX(updated, @at) WHERE id = @id", new { at, id = encounterId }, transaction);
        }

        return encounterId;
    }

    public int? FindOpen(Encounter visit, long open_since, int player_id, IDbTransaction? transaction = null)
    {
        const string sql = @"SELECT e.id FROM encounters e WHERE e.interaction = 1 AND e.territory_type_id = @territory_id AND e.ward IS @ward AND e.world_id IS @world_id AND e.created >= @open_since
                             AND EXISTS (SELECT 1 FROM interactions i WHERE i.encounter_id = e.id AND i.player_id = @player_id)
                             ORDER BY e.ended DESC LIMIT 1";
        return this.Connection.QueryFirstOrDefault<int?>(sql, new { open_since = open_since, player_id = player_id, territory_id = (int)visit.TerritoryTypeId, ward = visit.Ward, world_id = (int?)visit.WorldId }, transaction);
    }

    public void Merge(int kept_id, int merged_id)
    {
        const string sql = @"UPDATE interactions SET encounter_id = @keptId WHERE encounter_id = @mergedId;
                             DELETE FROM player_encounters WHERE encounter_id = @mergedId AND player_id IN (SELECT player_id FROM player_encounters WHERE encounter_id = @keptId);
                             UPDATE player_encounters SET encounter_id = @keptId WHERE encounter_id = @mergedId;
                             UPDATE encounters SET
                                 created = MIN(created, (SELECT created FROM encounters WHERE id = @mergedId)),
                                 ended = MAX(ended, (SELECT ended FROM encounters WHERE id = @mergedId)),
                                 rating = COALESCE(rating, (SELECT rating FROM encounters WHERE id = @mergedId)),
                                 notes = COALESCE(notes, (SELECT notes FROM encounters WHERE id = @mergedId))
                             WHERE id = @keptId;
                             DELETE FROM encounters WHERE id = @mergedId;";
        using var transaction = this.Connection.BeginTransaction();
        this.Connection.Execute(sql, new { keptId = kept_id, mergedId = merged_id }, transaction);
        transaction.Commit();
    }

    private int CreateEncounter(Encounter visit, ulong your_content_id, long at, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO encounters (created, updated, ended, territory_type_id, ward, world_id, session_started, your_content_id, interaction)
                             VALUES (@at, @at, @at, @territory_id, @ward, @world_id, @session_started, @your_content_id, 1) RETURNING id";
        return this.Connection.ExecuteScalar<int>(sql, new { at, territory_id = (int)visit.TerritoryTypeId, ward = visit.Ward, world_id = (int?)visit.WorldId, session_started = visit.SessionStarted, your_content_id = (long)your_content_id }, transaction);
    }

    private void SaveParticipant(int encounter_id, int player_id, SeenEmote emote, IDbTransaction transaction)
    {
        if (this.Connection.Execute("UPDATE player_encounters SET ended = MAX(ended, @at), updated = MAX(updated, @at) WHERE encounter_id = @encounter_id AND player_id = @player_id", new { at = emote.At, encounter_id = encounter_id, player_id = player_id }, transaction) > 0)
        {
            return;
        }

        const string sql = @"INSERT INTO player_encounters (created, updated, ended, job_id, job_lvl, player_id, encounter_id, x, z, map_id)
                             VALUES (@at, @at, @at, @job_id, @job_lvl, @player_id, @encounter_id, @x, @z, @map_id)";
        this.Connection.Execute(sql, new { at = emote.At, job_id = (long)emote.Player.ClassJob, job_lvl = (int)emote.Player.Level, player_id = player_id, encounter_id = encounter_id, x = emote.Position.X, z = emote.Position.Y, map_id = (int)emote.MapId }, transaction);
    }

    private void CreateEmote(int encounter_id, int player_id, SeenEmote emote, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO interactions (created, encounter_id, player_id, kind, emote_id, from_you, is_message_hidden, is_untargeted, target_player_id, x, z, map_id)
                             VALUES (@created, @encounter_id, @player_id, @kind, @emote_id, @from_you, @is_message_hidden, @is_untargeted, @target_player_id, @x, @z, @map_id)";
        this.Connection.Execute(sql, new
        {
            created = emote.At,
            encounter_id = encounter_id,
            player_id = player_id,
            kind = (int)InteractionKind.Emote,
            emote_id = (int)emote.EmoteId,
            from_you = emote.IsFromYou,
            is_message_hidden = emote.IsMessageHidden,
            is_untargeted = emote.IsUntargeted,
            target_player_id = emote.TargetPlayerId,
            x = emote.Position.X,
            z = emote.Position.Y,
            map_id = (int)emote.MapId,
        }, transaction);
    }

    public List<Interaction> GetByEncounter(int encounter_id)
    {
        return this.Find("i.encounter_id = @id", encounter_id);
    }

    public List<Interaction> GetByPlayer(int player_id)
    {
        return this.Find("i.encounter_id IN (SELECT encounter_id FROM interactions WHERE player_id = @id)", player_id);
    }

    public int? FindVisitId(int interaction_id)
    {
        const string sql = @"SELECT v.id FROM encounters m JOIN encounters v ON v.interaction = 0 AND v.hunt_train = 0 AND v.fate_farm = 0 AND v.territory_type_id = m.territory_type_id AND v.ward IS m.ward AND v.world_id IS m.world_id
                             AND m.created >= v.created AND (v.ended = 0 OR m.created <= v.ended) WHERE m.id = @interactionId ORDER BY v.created DESC LIMIT 1";
        return this.Connection.QueryFirstOrDefault<int?>(sql, new { interactionId = interaction_id });
    }

    public List<Interaction> GetDuringVisit(int visit_id)
    {
        return this.Find(@"i.encounter_id IN (SELECT m.id FROM encounters v JOIN encounters m ON m.interaction = 1 AND m.territory_type_id = v.territory_type_id AND m.ward IS v.ward AND m.world_id IS v.world_id
                                  AND m.created >= v.created AND (v.ended = 0 OR m.created <= v.ended) WHERE v.id = @id)", visit_id);
    }

    private List<Interaction> Find(string filter, int searched_id)
    {
        try
        {
            return this.Connection.Query<InteractionRow>($"{SelectInteractions} WHERE {filter} ORDER BY i.created DESC", new { id = searched_id }).Select(r => r.ToInteraction())
                                                                                                                                                  .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to list interactions.");
            return [];
        }
    }

    public Dictionary<int, List<int>> GetPlayerIdsByEncounter()
    {
        try
        {
            const string sql = "SELECT encounter_id AS EncounterId, player_id AS PlayerId FROM interactions GROUP BY encounter_id, player_id ORDER BY MIN(created)";
            return this.Connection.Query<(int EncounterId, int PlayerId)>(sql).GroupBy(r => r.EncounterId)
                                                                              .ToDictionary(g => g.Key, g => g.Select(r => r.PlayerId)
                                                                                                              .ToList());
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to list interaction players.");
            return [];
        }
    }

    public Dictionary<int, int> GetVisitCounts()
    {
        try
        {
            const string sql = "SELECT player_id AS PlayerId, COUNT(DISTINCT encounter_id) AS Visits FROM interactions GROUP BY player_id";
            return this.Connection.Query<(int PlayerId, int Visits)>(sql).ToDictionary(r => r.PlayerId, r => r.Visits);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to count interactions.");
            return [];
        }
    }

    #endregion

    #region Nested Classes

    private sealed class InteractionRow
    {
        #region Properties

        public long Id { get; init; }

        public long Created { get; init; }

        public long EncounterId { get; init; }

        public long PlayerId { get; init; }

        public long Kind { get; init; }

        public long? EmoteId { get; init; }

        public long FromYou { get; init; }

        public long MessageHidden { get; init; }

        public long Untargeted { get; init; }

        public long? TargetPlayerId { get; init; }

        public long TerritoryId { get; init; }

        public long? Ward { get; init; }

        #endregion

        #region Methods

        public Interaction ToInteraction()
        {
            return new((int)this.Id, this.Created, (int)this.EncounterId, (int)this.PlayerId, (InteractionKind)this.Kind, (uint)(this.EmoteId ?? 0), this.FromYou != 0, this.MessageHidden != 0, this.Untargeted != 0, (int?)this.TargetPlayerId, (uint)this.TerritoryId, (int?)this.Ward);
        }

        #endregion
    }

    #endregion
}
