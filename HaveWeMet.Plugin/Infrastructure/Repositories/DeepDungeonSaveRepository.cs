using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class DeepDungeonSaveRepository : BaseRepository
{
    #region Fields

    private const string SelectSaves = @"
        SELECT id AS Id, content_id AS ContentId, deep_dungeon_id AS DeepDungeonId, last_set AS LastSet, party AS Party, poms AS Poms, active AS Active, encounter_id AS EncounterId
        FROM deep_dungeon_saves";

    #endregion

    #region Constructors

    public DeepDungeonSaveRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public List<DeepDungeonSave> FindCandidates(ulong contentId, uint deepDungeonId, int lastSet, string party) =>
        this.QuerySaves(
            "active = 1 AND content_id = @content_id AND deep_dungeon_id = @deep_dungeon_id AND last_set = @last_set AND party = @party ORDER BY updated DESC",
            new { content_id = (long)contentId, deep_dungeon_id = (int)deepDungeonId, last_set = lastSet, party },
            $"saves that could continue into set {lastSet + 1}");

    public int CreateSave(int encounterId, ulong contentId, uint deepDungeonId, int lastSet, string party, string poms)
    {
        const string sql = @"
            INSERT INTO deep_dungeon_saves (encounter_id, content_id, deep_dungeon_id, last_set, party, poms, created, updated)
            VALUES (@encounter_id, @content_id, @deep_dungeon_id, @last_set, @party, @poms, @now, @now)
            RETURNING id";
        try
        {
            return this.Connection.ExecuteScalar<int>(sql, new { encounter_id = encounterId, content_id = (long)contentId, deep_dungeon_id = (int)deepDungeonId, last_set = lastSet, party, poms, now = Now() });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to create a save for deep dungeon {deepDungeonId}.");
            return 0;
        }
    }

    public void SetEncounter(int saveId, int encounterId) =>
        this.Run("UPDATE deep_dungeon_saves SET encounter_id = @encounter_id WHERE id = @id", new { id = saveId, encounter_id = encounterId }, $"link save {saveId} to encounter {encounterId}");

    public void RecordCompletion(int saveId, int lastSet, string party, string poms) =>
        this.Run("UPDATE deep_dungeon_saves SET last_set = @last_set, party = @party, poms = @poms, updated = @now WHERE id = @id",
            new { id = saveId, last_set = lastSet, party, poms, now = Now() }, $"record a completed set on save {saveId}");

    public List<DeepDungeonSave> GetActiveSaves(ulong contentId, uint deepDungeonId) =>
        this.QuerySaves("active = 1 AND content_id = @content_id AND deep_dungeon_id = @deep_dungeon_id",
            new { content_id = (long)contentId, deep_dungeon_id = (int)deepDungeonId }, $"active saves for deep dungeon {deepDungeonId}");

    public void Deactivate(int saveId) =>
        this.Run("UPDATE deep_dungeon_saves SET active = 0, updated = @now WHERE id = @id", new { id = saveId, now = Now() }, $"deactivate save {saveId}");

    private List<DeepDungeonSave> QuerySaves(string where, object parameters, string description)
    {
        try
        {
            return this.Connection.Query<SaveRow>($"{SelectSaves} WHERE {where}", parameters).Select(row => row.ToSave()).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get {description}.");
            return [];
        }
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

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    #endregion

    #region Nested Classes

    private sealed class SaveRow
    {
        #region Properties

        public int Id { get; init; }

        public long ContentId { get; init; }

        public int DeepDungeonId { get; init; }

        public int LastSet { get; init; }

        public string Party { get; init; } = string.Empty;

        public string Poms { get; init; } = string.Empty;

        public bool Active { get; init; }

        public int? EncounterId { get; init; }

        #endregion

        #region Methods

        public DeepDungeonSave ToSave() => new(this.Id, (ulong)this.ContentId, (uint)this.DeepDungeonId, this.LastSet, this.Party, this.Poms, this.Active, this.EncounterId ?? 0);

        #endregion
    }

    #endregion
}
