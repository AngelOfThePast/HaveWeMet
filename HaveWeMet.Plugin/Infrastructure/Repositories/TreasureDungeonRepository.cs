using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class TreasureDungeonRepository : BaseRepository
{
    #region Constructors

    public TreasureDungeonRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int AddSummon(int encounter_id, TreasureSummon summon)
    {
        const string sql = @"INSERT INTO treasure_summons (encounter_id, name_id, kind, seen, beaten)
                             VALUES (@encounter_id, @name_id, @kind, @seen, @beaten) RETURNING id";
        return this.Connection.ExecuteScalar<int>(sql, new
        {
            encounter_id = encounter_id,
            name_id = (int)summon.NameId,
            kind = (int)summon.Kind,
            seen = summon.Seen,
            beaten = summon.IsBeaten ? 1 : 0,
        });
    }

    public void MarkBeaten(int summon_id)
    {
        this.Connection.Execute("UPDATE treasure_summons SET beaten = 1 WHERE id = @id", new { id = summon_id });
    }

    public void MarkLatestBeaten(int encounter_id)
    {
        const string sql = @"UPDATE treasure_summons SET beaten = 1
                             WHERE id = (SELECT MAX(id) FROM treasure_summons WHERE encounter_id = @encounter_id AND kind NOT IN @other_kinds)";
        this.Connection.Execute(sql, new { encounter_id = encounter_id, other_kinds = new[] { (int)TreasureSummonKind.Failed, (int)TreasureSummonKind.RareGuest } });
    }

    public void ReachChamber(int encounter_id, int chamber)
    {
        this.Connection.Execute("UPDATE encounters SET treasure_chamber = MAX(COALESCE(treasure_chamber, 0), @chamber) WHERE id = @id", new { id = encounter_id, chamber = chamber });
    }

    public int? GetChamberReached(int encounter_id)
    {
        try
        {
            return this.Connection.QueryFirstOrDefault<int?>("SELECT treasure_chamber FROM encounters WHERE id = @id", new { id = encounter_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get the chamber reached in encounter {encounter_id}.");
            return null;
        }
    }

    public List<TreasureSummon> GetSummons(int encounter_id)
    {
        const string sql = "SELECT name_id AS NameId, kind AS Kind, seen AS Seen, beaten AS Beaten FROM treasure_summons WHERE encounter_id = @encounter_id ORDER BY seen, id";
        try
        {
            var summons = this.Connection.Query<TreasureSummonDTO>(sql, new { encounter_id = encounter_id })
                                         .Select(s => new TreasureSummon((uint)s.NameId, (TreasureSummonKind)s.Kind, s.Seen, s.Beaten != 0))
                                         .ToList();
            var latest = summons.FindLastIndex(s => s.Kind != TreasureSummonKind.RareGuest);
            return summons.Select((s, i) => s with { IsDrivenOff = s.Kind == TreasureSummonKind.Failed &&
                                                                   i < latest })
                          .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get the summons in encounter {encounter_id}.");
            return [];
        }
    }

    #endregion

    #region Nested Classes

    private sealed class TreasureSummonDTO
    {
        #region Properties

        public long NameId { get; init; }

        public long Kind { get; init; }

        public long Seen { get; init; }

        public long Beaten { get; init; }

        #endregion
    }

    #endregion
}
