using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

namespace HaveWeMet;

public class DeepDungeonSaveRepository : RepositoryBase
{
    #region Fields

    private const string SelectSaves = @"
        SELECT id AS Id, content_id AS ContentId, deep_dungeon_id AS DeepDungeonId, last_set AS LastSet, party AS Party, poms AS Poms, active AS Active, encounter_id AS EncounterId
        FROM deep_dungeon_saves";

    #endregion

    #region Constructors

    public DeepDungeonSaveRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<DeepDungeonSave> FindCandidates(ulong content_id, uint deep_dungeon_id, int last_set, string party)
    {
        return this.QuerySaves(
            "active = 1 AND content_id = @content_id AND deep_dungeon_id = @deep_dungeon_id AND last_set = @last_set AND party = @party ORDER BY updated DESC",
            new { content_id = (long)content_id, deep_dungeon_id = (int)deep_dungeon_id, last_set, party },
            $"saves that could continue into set {last_set + 1}");
    }

    public List<DeepDungeonSave> GetActiveSaves(ulong content_id, uint deep_dungeon_id)
    {
        return this.QuerySaves("active = 1 AND content_id = @content_id AND deep_dungeon_id = @deep_dungeon_id",
            new { content_id = (long)content_id, deep_dungeon_id = (int)deep_dungeon_id }, $"active saves for deep dungeon {deep_dungeon_id}");
    }

    private List<DeepDungeonSave> QuerySaves(string condition, object parameters, string description)
    {
        return this.Read<DeepDungeonSaveDTO>($"{SelectSaves} WHERE {condition}", parameters, $"get {description}").Select(ToSave)
                                                                                                                  .ToList();
    }

    private static DeepDungeonSave ToSave(DeepDungeonSaveDTO saved_deep_dungeon_save)
    {
        return new(saved_deep_dungeon_save.Id, (ulong)saved_deep_dungeon_save.ContentId, (uint)saved_deep_dungeon_save.DeepDungeonId, saved_deep_dungeon_save.LastSet, saved_deep_dungeon_save.Party, saved_deep_dungeon_save.Poms, saved_deep_dungeon_save.Active, saved_deep_dungeon_save.EncounterId ?? 0);
    }

    #endregion

    #region Add

    public int CreateSave(int encounter_id, ulong content_id, uint deep_dungeon_id, int last_set, string party, string poms)
    {
        const string sql = @"
            INSERT INTO deep_dungeon_saves (encounter_id, content_id, deep_dungeon_id, last_set, party, poms, created, updated)
            VALUES (@encounter_id, @content_id, @deep_dungeon_id, @last_set, @party, @poms, @now, @now)
            RETURNING id";
        return this.Insert(sql, new { encounter_id, content_id = (long)content_id, deep_dungeon_id = (int)deep_dungeon_id, last_set, party, poms, now = Now() }, $"create a save for deep dungeon {deep_dungeon_id}");
    }

    #endregion

    #region Update

    public void SetEncounter(int save_id, int encounter_id)
    {
        this.Run("UPDATE deep_dungeon_saves SET encounter_id = @encounter_id WHERE id = @id", new { id = save_id, encounter_id }, $"link save {save_id} to encounter {encounter_id}");
    }

    public void RecordCompletion(int save_id, int last_set, string party, string poms)
    {
        this.Run("UPDATE deep_dungeon_saves SET last_set = @last_set, party = @party, poms = @poms, updated = @now WHERE id = @id",
            new { id = save_id, last_set, party, poms, now = Now() }, $"record a completed set on save {save_id}");
    }

    public void Deactivate(int save_id)
    {
        this.Run("UPDATE deep_dungeon_saves SET active = 0, updated = @now WHERE id = @id", new { id = save_id, now = Now() }, $"deactivate save {save_id}");
    }

    #endregion

    #region Helpers

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    #endregion

    #region Nested Classes

    private sealed class DeepDungeonSaveDTO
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
    }

    #endregion
}
