using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class FateRepository : BaseRepository
{
    #region Fields

    private const string SelectMarks = @"SELECT encounter_id AS EncounterId, fate_id AS FateId, territory_type_id AS TerritoryId, world_id AS WorldId, x AS X, z AS Z, started AS Started, ended AS Ended, beaten AS Beaten, player_ids AS PlayerIds
                                         FROM fate_marks";

    #endregion

    #region Constructors

    public FateRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int? FindFarm(ulong your_content_id, long ended_since)
    {
        const string sql = "SELECT id FROM encounters WHERE fate_farm = 1 AND your_content_id = @your_content_id AND ended >= @ended_since ORDER BY ended DESC LIMIT 1";
        return this.Connection.QueryFirstOrDefault<int?>(sql, new { your_content_id = (long)your_content_id, ended_since = ended_since });
    }

    public HashSet<int> GetPlayerIds(int encounter_id)
    {
        return this.Connection.Query<int>("SELECT player_id FROM player_encounters WHERE encounter_id = @id", new { id = encounter_id }).ToHashSet();
    }

    public int Save(FateRecord fate, int? farm_id)
    {
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            var encounterId = farm_id ?? this.CreateFarm(fate, transaction);
            if (farm_id != null)
            {
                this.ContinueFarm(encounterId, fate, transaction);
            }

            this.SaveParticipants(encounterId, fate, transaction);
            this.InsertMark(encounterId, fate.Mark, transaction);
            transaction.Commit();
            return encounterId;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, $"Failed to save FATE {fate.Mark.FateId}.");
            return 0;
        }
    }

    public ILookup<int, FateMark> GetAllMarks()
    {
        return this.Query($"{SelectMarks} ORDER BY started", null).ToLookup(r => (int)r.EncounterId, r => r.ToMark());
    }

    private List<MarkRow> Query(string sql, object? parameters)
    {
        try
        {
            return this.Connection.Query<MarkRow>(sql, parameters).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get FATEs.");
            return [];
        }
    }

    private int CreateFarm(FateRecord fate, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO encounters (created, updated, territory_type_id, ended, your_jobs, your_content_id, session_started, fate_farm)
                             VALUES (@created, @updated, @territory_type_id, @ended, @your_jobs, @your_content_id, @session_started, 1) RETURNING id";
        return this.Connection.ExecuteScalar<int>(sql, new
        {
            created = fate.Mark.Started,
            updated = fate.Mark.Ended,
            territory_type_id = (int)fate.Mark.TerritoryId,
            ended = fate.Mark.Ended,
            your_jobs = IdListFormat.Join(fate.YourJobIds),
            your_content_id = (long)fate.YourContentId,
            session_started = fate.SessionStarted,
        }, transaction);
    }

    private void ContinueFarm(int encounter_id, FateRecord fate, IDbTransaction transaction)
    {
        var yourJobs = this.Connection.ExecuteScalar<string?>("SELECT your_jobs FROM encounters WHERE id = @id", new { id = encounter_id }, transaction);
        this.Connection.Execute("UPDATE encounters SET ended = MAX(ended, @ended), updated = MAX(updated, @ended), your_jobs = @your_jobs WHERE id = @id", new
        {
            id = encounter_id,
            ended = fate.Mark.Ended,
            your_jobs = IdListFormat.Join(IdListFormat.Parse(yourJobs ?? string.Empty).Union(fate.YourJobIds)
                                                                                      .ToList()),
        }, transaction);
    }

    private void SaveParticipants(int encounter_id, FateRecord fate, IDbTransaction transaction)
    {
        foreach (var participant in fate.Participants)
        {
            var row = new
            {
                job = (long)participant.JobId,
                job_lvl = (int)participant.Level,
                player_id = participant.PlayerId,
                encounter_id = encounter_id,
                started = fate.Mark.Started,
                ended = fate.Mark.Ended,
                in_party = participant.InParty ? 1 : 0,
            };
            const string updateSql = @"UPDATE player_encounters SET ended = MAX(ended, @ended), updated = MAX(updated, @ended), in_party = MAX(in_party, @in_party)
                                       WHERE encounter_id = @encounter_id AND player_id = @player_id";
            if (this.Connection.Execute(updateSql, row, transaction) > 0)
            {
                this.Connection.Execute($"UPDATE player_encounters SET {JobListSql.Append} WHERE encounter_id = @encounter_id AND player_id = @player_id AND {JobListSql.IsNew}", row, transaction);
                continue;
            }

            const string insertSql = @"INSERT INTO player_encounters (job_id, job_lvl, player_id, encounter_id, created, updated, ended, marker_ids, in_party)
                                       VALUES (@job, @job_lvl, @player_id, @encounter_id, @started, @ended, @ended, '', @in_party)";
            this.Connection.Execute(insertSql, row, transaction);
        }
    }

    private void InsertMark(int encounter_id, FateMark mark, IDbTransaction transaction)
    {
        const string sql = @"INSERT INTO fate_marks (encounter_id, fate_id, territory_type_id, world_id, x, z, started, ended, beaten, player_ids)
                             VALUES (@encounter_id, @fate_id, @territory_type_id, @world_id, @x, @z, @started, @ended, @beaten, @player_ids)";
        this.Connection.Execute(sql, new
        {
            encounter_id = encounter_id,
            fate_id = (int)mark.FateId,
            territory_type_id = (int)mark.TerritoryId,
            world_id = (int)mark.WorldId,
            x = mark.X,
            z = mark.Z,
            started = mark.Started,
            ended = mark.Ended,
            beaten = mark.IsBeaten ? 1 : 0,
            player_ids = IdListFormat.Join(mark.PlayerIds),
        }, transaction);
    }

    #endregion

    #region Nested Classes

    private sealed class MarkRow
    {
        #region Properties

        public long EncounterId { get; init; }

        public long FateId { get; init; }

        public long TerritoryId { get; init; }

        public long WorldId { get; init; }

        public double X { get; init; }

        public double Z { get; init; }

        public long Started { get; init; }

        public long Ended { get; init; }

        public long Beaten { get; init; }

        public string PlayerIds { get; init; } = string.Empty;

        #endregion

        #region Methods

        public FateMark ToMark()
        {
            return new((uint)this.FateId, (uint)this.TerritoryId, (uint)this.WorldId, (float)this.X, (float)this.Z, this.Started, this.Ended, this.Beaten != 0, IdListFormat.Parse(this.PlayerIds));
        }

        #endregion
    }

    #endregion
}
