using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class InteractionRepository : RepositoryBase
{
    #region Fields

    private const string SelectInteractions = @"SELECT i.id AS Id, i.created AS Created, i.encounter_id AS EncounterId, i.player_id AS PlayerId, i.kind AS Kind, i.emote_id AS EmoteId,
                                                       i.from_you AS FromYou, i.is_message_hidden AS MessageHidden, i.is_untargeted AS Untargeted, i.target_player_id AS TargetPlayerId, e.territory_type_id AS TerritoryId, e.ward AS Ward
                                                FROM interactions i JOIN encounters e ON e.id = i.encounter_id";

    #endregion

    #region Constructors

    public InteractionRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public int? FindOpen(Encounter visit, long open_since, int player_id, IDbTransaction? transaction = null)
    {
        const string sql = @"SELECT e.id FROM encounters e WHERE e.interaction = 1 AND e.territory_type_id = @territory_id AND e.ward IS @ward AND e.world_id IS @world_id AND e.created >= @open_since
                             AND EXISTS (SELECT 1 FROM interactions i WHERE i.encounter_id = e.id AND i.player_id = @player_id)
                             ORDER BY e.ended DESC LIMIT 1";
        return this.Connection.QueryFirstOrDefault<int?>(sql, new { open_since, player_id, territory_id = (int)visit.TerritoryTypeId, ward = visit.Ward, world_id = (int?)visit.WorldId }, transaction);
    }

    public List<Interaction> GetByEncounter(int encounter_id) => this.Find("i.encounter_id = @id", encounter_id);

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
        return this.Read<InteractionDTO>($"{SelectInteractions} WHERE {filter} ORDER BY i.created DESC", new { id = searched_id }, "list interactions").Select(ToInteraction)
                                                                                                                                                       .ToList();
    }

    public Dictionary<int, List<int>> GetPlayerIdsByEncounter()
    {
        const string sql = "SELECT encounter_id AS EncounterId, player_id AS PlayerId FROM interactions GROUP BY encounter_id, player_id ORDER BY MIN(created)";
        return this.Read<(int EncounterId, int PlayerId)>(sql, null, "list interaction players").GroupBy(r => r.EncounterId)
                                                                                                .ToDictionary(g => g.Key, g => g.Select(r => r.PlayerId)
                                                                                                                                .ToList());
    }

    public Dictionary<int, int> GetVisitCounts()
    {
        const string sql = "SELECT player_id AS PlayerId, COUNT(DISTINCT encounter_id) AS Visits FROM interactions GROUP BY player_id";
        return this.Read<(int PlayerId, int Visits)>(sql, null, "count interactions").ToDictionary(r => r.PlayerId, r => r.Visits);
    }

    #endregion

    #region Add

    public int SaveEmote(Encounter visit, ulong your_content_id, long open_since, int player_id, SeenEmote emote)
    {
        using var turn = SaveTurn.EnterScope();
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
            this.Execute("UPDATE encounters SET ended = MAX(ended, @at), updated = MAX(updated, @at) WHERE id = @id", new { at, id = encounterId }, transaction);
        }

        return encounterId;
    }

    private int CreateEncounter(Encounter visit, ulong your_content_id, long at, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO encounters (created, updated, ended, territory_type_id, ward, world_id, session_started, your_content_id, interaction)
                             VALUES (@at, @at, @at, @territory_id, @ward, @world_id, @session_started, @your_content_id, 1) RETURNING id";
        return this.ExecuteScalar<int>(sql, new { at, territory_id = (int)visit.TerritoryTypeId, ward = visit.Ward, world_id = (int?)visit.WorldId, session_started = visit.SessionStarted, your_content_id = (long)your_content_id }, transaction);
    }

    private void SaveParticipant(int encounter_id, int player_id, SeenEmote emote, IDbTransaction transaction)
    {
        if (this.Execute("UPDATE player_encounters SET ended = MAX(ended, @at), updated = MAX(updated, @at) WHERE encounter_id = @encounter_id AND player_id = @player_id", new { at = emote.At, encounter_id, player_id }, transaction) > 0)
        {
            return;
        }

        const string sql = @"INSERT INTO player_encounters (created, updated, ended, job_id, job_lvl, player_id, encounter_id, x, z, map_id)
                             VALUES (@at, @at, @at, @job_id, @job_lvl, @player_id, @encounter_id, @x, @z, @map_id)";
        this.Execute(sql, new { at = emote.At, job_id = (long)emote.Player.ClassJob, job_lvl = (int)emote.Player.Level, player_id, encounter_id, x = emote.Position.X, z = emote.Position.Y, map_id = (int)emote.MapId }, transaction);
    }

    private void CreateEmote(int encounter_id, int player_id, SeenEmote emote, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO interactions (created, encounter_id, player_id, kind, emote_id, from_you, is_message_hidden, is_untargeted, target_player_id, x, z, map_id)
                             VALUES (@created, @encounter_id, @player_id, @kind, @emote_id, @from_you, @is_message_hidden, @is_untargeted, @target_player_id, @x, @z, @map_id)";
        this.Execute(sql, new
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

    #endregion

    #region Update

    public void Merge(int kept_id, int merged_id)
    {
        const string sql = @"UPDATE interactions SET encounter_id = @keptId WHERE encounter_id = @mergedId;
                             UPDATE player_encounters SET ended = MAX(ended, (SELECT p.ended FROM player_encounters p WHERE p.encounter_id = @mergedId AND p.player_id = player_encounters.player_id))
                             WHERE encounter_id = @keptId AND player_id IN (SELECT player_id FROM player_encounters WHERE encounter_id = @mergedId);
                             DELETE FROM player_encounters WHERE encounter_id = @mergedId AND player_id IN (SELECT player_id FROM player_encounters WHERE encounter_id = @keptId);
                             UPDATE player_encounters SET encounter_id = @keptId WHERE encounter_id = @mergedId;
                             UPDATE encounters SET
                                 created = MIN(created, (SELECT created FROM encounters WHERE id = @mergedId)),
                                 ended = MAX(ended, (SELECT ended FROM encounters WHERE id = @mergedId))
                             WHERE id = @keptId;
                             DELETE FROM encounters WHERE id = @mergedId;";
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        this.Execute(EncounterMemorySql.Move, new { fromId = merged_id, intoId = kept_id }, transaction);
        this.Execute(sql, new { keptId = kept_id, mergedId = merged_id }, transaction);
        transaction.Commit();
    }

    private static Interaction ToInteraction(InteractionDTO saved_interaction)
    {
        return new((int)saved_interaction.Id, saved_interaction.Created, (int)saved_interaction.EncounterId, (int)saved_interaction.PlayerId, (InteractionKind)saved_interaction.Kind, (uint)(saved_interaction.EmoteId ?? 0), saved_interaction.FromYou != 0, saved_interaction.MessageHidden != 0, saved_interaction.Untargeted != 0, (int?)saved_interaction.TargetPlayerId, (uint)saved_interaction.TerritoryId, (int?)saved_interaction.Ward);
    }

    #endregion

    #region Nested Classes

    private sealed class InteractionDTO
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
    }

    #endregion
}
