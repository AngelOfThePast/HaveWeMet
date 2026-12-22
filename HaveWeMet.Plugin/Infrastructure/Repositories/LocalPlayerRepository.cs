using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class LocalPlayerRepository : BaseRepository
{
    #region Constructors

    public LocalPlayerRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public List<LocalPlayer> GetAllLocalPlayers()
    {
        const string sql = "SELECT * FROM local_players";
        var localPlayerDTOs = this.Connection.Query<LocalPlayerDTO>(sql).ToList();
        return localPlayerDTOs.Select(d => this.Mapper.Map<LocalPlayer>(d))
                              .ToList();
    }

    public LocalPlayer? GetLocalPlayer(ulong content_id)
    {
        const string sql = "SELECT * FROM local_players WHERE content_id = @contentId";
        var localPlayerDTO = this.Connection.QuerySingleOrDefault<LocalPlayerDTO>(sql, new { contentId = content_id });
        return localPlayerDTO == null ? null : this.Mapper.Map<LocalPlayer>(localPlayerDTO);
    }

    public int CreateLocalPlayer(LocalPlayer local_player)
    {
        var localPlayerDTO = this.Mapper.Map<LocalPlayerDTO>(local_player);
        SetCreateTimestamp(localPlayerDTO);
        const string sql = @"
            INSERT INTO local_players (content_id, name, world_id, customize, key, created, updated)
            VALUES (@content_id, @name, @world_id, @customize, @key, @created, @updated)
            RETURNING id;";
        return this.Connection.ExecuteScalar<int>(sql, localPlayerDTO);
    }

    public void UpdateLocalPlayer(LocalPlayer local_player)
    {
        var localPlayerDTO = this.Mapper.Map<LocalPlayerDTO>(local_player);
        SetUpdateTimestamp(localPlayerDTO);
        const string sql = @"
            UPDATE local_players
            SET name = @name,
                world_id = @world_id,
                customize = @customize,
                key = @key,
                updated = @updated
            WHERE id = @id;";
        this.Connection.Execute(sql, localPlayerDTO);
    }

    public void DeleteLocalPlayer(int local_player_id)
    {
        const string sql = "DELETE FROM local_players WHERE id = @id";
        this.Connection.Execute(sql, new { id = local_player_id });
    }

    #endregion
}
