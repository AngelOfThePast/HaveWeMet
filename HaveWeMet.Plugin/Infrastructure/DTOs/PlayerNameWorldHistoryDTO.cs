using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerNameWorldHistoryDTO : DTO
{
    #region Properties

    public bool is_migrated { get; set; }

    public PlayerHistorySource source { get; set; }

    public string player_name { get; set; } = string.Empty;

    public uint world_id { get; set; }

    public int player_id { get; set; }

    #endregion
}
