using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class HuntTrainRepository : RepositoryBase
{
    #region Fields

    private const int MaxIdsPerQuery = 500;

    #endregion

    #region Constructors

    public HuntTrainRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<HuntTrainMark> GetMarks(int encounter_id)
    {
        const string sql = @"SELECT mark_id AS MarkId, territory_type_id AS TerritoryId, x AS X, z AS Z, started AS Started, ended AS Ended
                             FROM hunt_train_marks WHERE encounter_id = @encounter_id ORDER BY started";
        return this.Read<HuntTrainMarkDTO>(sql, new { encounter_id }, $"get the marks of hunt train {encounter_id}").Select(ToMark)
                                                                                                                    .ToList();
    }

    public List<HuntTeleport> GetTeleports(int encounter_id)
    {
        const string sql = "SELECT territory_type_id AS TerritoryId, x AS X, z AS Z, landed AS Landed, by_gate AS ByGate, from_x AS FromX, from_z AS FromZ FROM hunt_train_teleports WHERE encounter_id = @encounter_id ORDER BY landed";
        return this.Read<HuntTeleportDTO>(sql, new { encounter_id }, $"get the teleports of hunt train {encounter_id}").Select(ToTeleport)
                                                                                                                       .ToList();
    }

    public List<(int Id, int PlayerId)> GetVisitMeetingsDuring(IReadOnlyCollection<uint> territory_ids, IReadOnlyCollection<int> player_ids, long started, long ended)
    {
        const string sql = @"SELECT pe.id AS Id, pe.player_id AS PlayerId FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id
                             WHERE e.zone_visit = 1 AND e.territory_type_id IN @territory_ids AND pe.player_id IN @player_ids
                               AND pe.created >= @started AND pe.created <= @ended AND pe.ended != 0
                               AND NOT EXISTS (SELECT 1 FROM player_encounters shared JOIN encounters met ON met.id = shared.encounter_id
                                               WHERE shared.player_id = pe.player_id AND met.interaction = 1 AND met.territory_type_id = e.territory_type_id AND met.created >= e.created AND (e.ended = 0 OR met.created <= e.ended))";
        return player_ids.Chunk(MaxIdsPerQuery)
                         .SelectMany(c => this.Read<(int Id, int PlayerId)>(sql, new { territory_ids = territory_ids.Select(i => (int)i), player_ids = c, started, ended }, "find zone visit meetings during a hunt train"))
                         .ToList();
    }

    #endregion

    #region Add

    public int CreateTrain(HuntTrainRecord train)
    {
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            var encounterId = this.InsertEncounter(train, transaction);
            this.InsertRiders(encounterId, train.Riders, transaction);
            this.InsertMarks(encounterId, train.Marks, transaction);

            const string sql = "INSERT INTO hunt_train_teleports (encounter_id, territory_type_id, x, z, landed, by_gate, from_x, from_z) VALUES (@encounter_id, @territory_type_id, @x, @z, @landed, @by_gate, @from_x, @from_z)";
            this.Execute(sql, train.Teleports.Select(t => new
            {
                encounter_id = encounterId,
                territory_type_id = (int)t.TerritoryId,
                x = t.X,
                z = t.Z,
                landed = t.Landed,
                by_gate = t.ByGate ? 1 : 0,
                from_x = t.FromX,
                from_z = t.FromZ,
            }), transaction);

            transaction.Commit();
            return encounterId;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, "Failed to save a hunt train.");
            return 0;
        }
    }

    private int InsertEncounter(HuntTrainRecord train, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO encounters (created, updated, territory_type_id, ended, your_jobs, your_content_id, hunt_train, session_started, hunt_label)
                             VALUES (@created, @updated, @territory_type_id, @ended, @your_jobs, @your_content_id, 1, @session_started, @hunt_label) RETURNING id";
        return this.ExecuteScalar<int>(sql, new
        {
            created = train.Started,
            updated = train.Ended,
            territory_type_id = (int)train.TerritoryId,
            ended = train.Ended,
            your_jobs = IdListFormat.Join(train.YourJobIds),
            your_content_id = (long)train.YourContentId,
            session_started = train.SessionStarted,
            hunt_label = train.Label,
        }, transaction);
    }

    private void InsertRiders(int encounter_id, IEnumerable<HuntTrainRider> riders, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO player_encounters (job_id, job_lvl, player_id, encounter_id, created, updated, ended, marker_ids, in_party)
                             VALUES (@job_id, @job_lvl, @player_id, @encounter_id, @created, @updated, @ended, @marker_ids, @in_party)";
        this.Execute(sql, riders.Select(r => new
        {
            job_id = (long)r.JobId,
            job_lvl = (int)r.Level,
            player_id = r.PlayerId,
            encounter_id = encounter_id,
            created = r.Started,
            updated = r.Ended,
            ended = r.Ended,
            marker_ids = IdListFormat.Join(r.MarkerIds),
            in_party = r.InParty ? 1 : 0,
        }), transaction);
    }

    private void InsertMarks(int encounter_id, IEnumerable<HuntTrainMark> marks, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO hunt_train_marks (encounter_id, mark_id, territory_type_id, x, z, started, ended)
                             VALUES (@encounter_id, @mark_id, @territory_type_id, @x, @z, @started, @ended)";
        this.Execute(sql, marks.Select(m => new
        {
            encounter_id = encounter_id,
            mark_id = (int)m.MarkId,
            territory_type_id = (int)m.TerritoryId,
            x = m.X,
            z = m.Z,
            started = m.Started,
            ended = m.Ended,
        }), transaction);
    }

    #endregion

    #region Delete

    public void DeletePlayerEncounters(IReadOnlyCollection<int> ids)
    {
        foreach (var chunk in ids.Chunk(MaxIdsPerQuery))
        {
            this.Run("DELETE FROM player_encounters WHERE id IN @ids", new { ids = chunk }, "delete zone visit meetings replaced by a hunt train");
        }
    }

    private static HuntTrainMark ToMark(HuntTrainMarkDTO saved_hunt_train_mark)
    {
        return new((uint)saved_hunt_train_mark.MarkId, (uint)saved_hunt_train_mark.TerritoryId, (float)saved_hunt_train_mark.X, (float)saved_hunt_train_mark.Z, saved_hunt_train_mark.Started, saved_hunt_train_mark.Ended);
    }

    private static HuntTeleport ToTeleport(HuntTeleportDTO saved_hunt_teleport)
    {
        return new((uint)saved_hunt_teleport.TerritoryId, (float)saved_hunt_teleport.X, (float)saved_hunt_teleport.Z, saved_hunt_teleport.Landed, saved_hunt_teleport.ByGate != 0, (float?)saved_hunt_teleport.FromX, (float?)saved_hunt_teleport.FromZ);
    }

    #endregion

    #region Nested Classes

    private sealed class HuntTrainMarkDTO
    {
        #region Properties

        public long MarkId { get; init; }

        public long TerritoryId { get; init; }

        public double X { get; init; }

        public double Z { get; init; }

        public long Started { get; init; }

        public long Ended { get; init; }

        #endregion
    }

    private sealed class HuntTeleportDTO
    {
        #region Properties

        public long TerritoryId { get; init; }

        public double X { get; init; }

        public double Z { get; init; }

        public long Landed { get; init; }

        public long ByGate { get; init; }

        public double? FromX { get; init; }

        public double? FromZ { get; init; }

        #endregion
    }

    #endregion
}
