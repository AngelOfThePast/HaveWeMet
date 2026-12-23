using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class TreasureDungeonRepository : RepositoryBase
{
    #region Constructors

    public TreasureDungeonRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public int? GetChamberReached(int encounter_id)
    {
        return this.ReadFirst<int?>("SELECT treasure_chamber FROM encounters WHERE id = @id", new { id = encounter_id }, $"get the chamber reached in encounter {encounter_id}");
    }

    public List<TreasureSummon> GetSummons(int encounter_id)
    {
        const string sql = "SELECT name_id AS NameId, kind AS Kind, seen AS Seen, beaten AS Beaten FROM treasure_summons WHERE encounter_id = @encounter_id ORDER BY seen, id";
        var summons = this.Read<TreasureSummonDTO>(sql, new { encounter_id }, $"get the summons in encounter {encounter_id}")
                                     .Select(s => new TreasureSummon((uint)s.NameId, (TreasureSummonKind)s.Kind, s.Seen, s.Beaten != 0))
                                     .ToList();
        var latest = summons.FindLastIndex(s => s.Kind != TreasureSummonKind.RareGuest);
        return summons.Select((s, i) => s with { IsDrivenOff = s.Kind == TreasureSummonKind.Failed && i < latest })
                      .ToList();
    }

    #endregion

    #region Add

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

    #endregion

    #region Update

    public void MarkBeaten(int summon_id) => this.Connection.Execute("UPDATE treasure_summons SET beaten = 1 WHERE id = @id", new { id = summon_id });

    public void MarkLatestBeaten(int encounter_id)
    {
        const string sql = @"UPDATE treasure_summons SET beaten = 1
                             WHERE id = (SELECT MAX(id) FROM treasure_summons WHERE encounter_id = @encounter_id AND kind NOT IN @other_kinds)";
        this.Connection.Execute(sql, new { encounter_id, other_kinds = new[] { (int)TreasureSummonKind.Failed, (int)TreasureSummonKind.RareGuest } });
    }

    public void ReachChamber(int encounter_id, int chamber)
    {
        this.Connection.Execute("UPDATE encounters SET treasure_chamber = MAX(COALESCE(treasure_chamber, 0), @chamber) WHERE id = @id", new { id = encounter_id, chamber });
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
