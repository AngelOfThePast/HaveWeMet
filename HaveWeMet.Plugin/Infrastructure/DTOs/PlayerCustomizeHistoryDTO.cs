using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class PlayerCustomizeHistoryDTO : DTO
{
    #region Properties

    public bool is_migrated { get; set; }

    public int player_id { get; set; }

    public byte[] customize { get; init; } = [];

    #endregion
}
