using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class HuntTrainRepository : BaseRepository
{
    #region Fields

    private const int MaxIdsPerQuery = 500;

    #endregion

    #region Constructors

    public HuntTrainRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int CreateTrain(HuntTrainRecord train)
    {
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            var encounterId = this.InsertEncounter(train, transaction);
            this.InsertRiders(encounterId, train.Riders, transaction);
            this.InsertMarks(encounterId, train.Marks, transaction);
            this.InsertTeleports(encounterId, train.Teleports, transaction);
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

    public List<HuntTrainMark> GetMarks(int encounter_id)
    {
        try
        {
            const string sql = @"SELECT mark_id AS MarkId, territory_type_id AS TerritoryId, x AS X, z AS Z, started AS Started, ended AS Ended
                                 FROM hunt_train_marks WHERE encounter_id = @encounter_id ORDER BY started";
            return this.Connection.Query<MarkRow>(sql, new { encounter_id = encounter_id }).Select(r => r.ToMark())
                                                                                           .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get the marks of hunt train {encounter_id}.");
            return [];
        }
    }

    public List<HuntTeleport> GetTeleports(int encounter_id)
    {
        try
        {
            const string sql = "SELECT territory_type_id AS TerritoryId, x AS X, z AS Z, landed AS Landed, by_gate AS ByGate, from_x AS FromX, from_z AS FromZ FROM hunt_train_teleports WHERE encounter_id = @encounter_id ORDER BY landed";
            return this.Connection.Query<TeleportRow>(sql, new { encounter_id = encounter_id }).Select(r => r.ToTeleport())
                                                                                               .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get the teleports of hunt train {encounter_id}.");
            return [];
        }
    }

    public List<(int Id, int PlayerId)> GetVisitMeetingsDuring(IReadOnlyCollection<uint> territory_ids, IReadOnlyCollection<int> player_ids, long started, long ended)
    {
        try
        {
            const string sql = @"SELECT pe.id AS Id, pe.player_id AS PlayerId FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id
                                 WHERE e.zone_visit = 1 AND e.territory_type_id IN @territory_ids AND pe.player_id IN @player_ids
                                   AND pe.created >= @started AND pe.created <= @ended AND pe.ended != 0
                                   AND NOT EXISTS (SELECT 1 FROM player_encounters shared JOIN encounters met ON met.id = shared.encounter_id
                                                   WHERE shared.player_id = pe.player_id AND met.interaction = 1 AND met.territory_type_id = e.territory_type_id AND met.created >= e.created AND (e.ended = 0 OR met.created <= e.ended))";
            return player_ids.Chunk(MaxIdsPerQuery)
                             .SelectMany(c => this.Connection.Query<(int Id, int PlayerId)>(sql, new { territory_ids = territory_ids.Select(i => (int)i), player_ids = c, started, ended }))
                             .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to find zone visit meetings during a hunt train.");
            return [];
        }
    }

    public void DeletePlayerEncounters(IReadOnlyCollection<int> ids)
    {
        try
        {
            foreach (var chunk in ids.Chunk(MaxIdsPerQuery))
            {
                this.Connection.Execute("DELETE FROM player_encounters WHERE id IN @ids", new { ids = chunk });
            }
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to delete zone visit meetings replaced by a hunt train.");
        }
    }

    private int InsertEncounter(HuntTrainRecord train, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO encounters (created, updated, territory_type_id, ended, your_jobs, your_content_id, hunt_train, session_started, hunt_label)
                             VALUES (@created, @updated, @territory_type_id, @ended, @your_jobs, @your_content_id, 1, @session_started, @hunt_label) RETURNING id";
        return this.Connection.ExecuteScalar<int>(sql, new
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
        this.Connection.Execute(sql, riders.Select(r => new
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

    private void InsertTeleports(int encounter_id, IEnumerable<HuntTeleport> teleports, IDbTransaction transaction)
    {
        const string sql = "INSERT INTO hunt_train_teleports (encounter_id, territory_type_id, x, z, landed, by_gate, from_x, from_z) VALUES (@encounter_id, @territory_type_id, @x, @z, @landed, @by_gate, @from_x, @from_z)";
        this.Connection.Execute(sql, teleports.Select(t => new
        {
            encounter_id = encounter_id,
            territory_type_id = (int)t.TerritoryId,
            x = t.X,
            z = t.Z,
            landed = t.Landed,
            by_gate = t.ByGate ? 1 : 0,
            from_x = t.FromX,
            from_z = t.FromZ,
        }), transaction);
    }

    private void InsertMarks(int encounter_id, IEnumerable<HuntTrainMark> marks, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO hunt_train_marks (encounter_id, mark_id, territory_type_id, x, z, started, ended)
                             VALUES (@encounter_id, @mark_id, @territory_type_id, @x, @z, @started, @ended)";
        this.Connection.Execute(sql, marks.Select(m => new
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

    #region Nested Classes

    private sealed class MarkRow
    {
        #region Properties

        public long MarkId { get; init; }

        public long TerritoryId { get; init; }

        public double X { get; init; }

        public double Z { get; init; }

        public long Started { get; init; }

        public long Ended { get; init; }

        #endregion

        #region Methods

        public HuntTrainMark ToMark()
        {
            return new((uint)this.MarkId, (uint)this.TerritoryId, (float)this.X, (float)this.Z, this.Started, this.Ended);
        }

        #endregion
    }

    private sealed class TeleportRow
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

        #region Methods

        public HuntTeleport ToTeleport()
        {
            return new((uint)this.TerritoryId, (float)this.X, (float)this.Z, this.Landed, this.ByGate != 0, (float?)this.FromX, (float?)this.FromZ);
        }

        #endregion
    }

    #endregion
}
