using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class LocalPlayerRepository : RepositoryBase
{
    #region Constructors

    public LocalPlayerRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<LocalPlayer> GetAllLocalPlayers()
    {
        const string sql = "SELECT * FROM local_players";
        return this.Connection.Query<LocalPlayerDTO>(sql).Select(d => this.Mapper.Map<LocalPlayer>(d))
                                                         .ToList();
    }

    public LocalPlayer? GetLocalPlayer(ulong content_id)
    {
        const string sql = "SELECT * FROM local_players WHERE content_id = @contentId";
        var savedCharacterDTO = this.Connection.QuerySingleOrDefault<LocalPlayerDTO>(sql, new { contentId = content_id });
        return savedCharacterDTO == null ? null : this.Mapper.Map<LocalPlayer>(savedCharacterDTO);
    }

    #endregion

    #region Add

    public int CreateLocalPlayer(LocalPlayer local_player)
    {
        var newCharacterDTO = this.Mapper.Map<LocalPlayerDTO>(local_player);
        SetCreateTimestamp(newCharacterDTO);
        const string sql = @"
            INSERT INTO local_players (content_id, name, world_id, customize, key, created, updated)
            VALUES (@content_id, @name, @world_id, @customize, @key, @created, @updated)
            RETURNING id;";
        return this.Connection.ExecuteScalar<int>(sql, newCharacterDTO);
    }

    #endregion

    #region Update

    public void UpdateLocalPlayer(LocalPlayer local_player)
    {
        var changedCharacterDTO = this.Mapper.Map<LocalPlayerDTO>(local_player);
        SetUpdateTimestamp(changedCharacterDTO);
        const string sql = @"
            UPDATE local_players
            SET name = @name,
                world_id = @world_id,
                customize = @customize,
                key = @key,
                updated = @updated
            WHERE id = @id;";
        this.Connection.Execute(sql, changedCharacterDTO);
    }

    #endregion

    #region Delete

    public void DeleteLocalPlayer(int local_player_id)
    {
        const string sql = "DELETE FROM local_players WHERE id = @id";
        this.Connection.Execute(sql, new { id = local_player_id });
    }

    #endregion
}
