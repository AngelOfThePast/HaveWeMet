namespace HaveWeMet;

using System.Collections.Generic;

public class PlayerConfigSet
{
    #region Properties

    public PlayerConfigType PlayerConfigType { get; set; }

    public PlayerConfig CurrentPlayerConfig { get; set; } = new();

    public List<PlayerConfig> GroupPlayerConfigs { get; set; } = [];

    #endregion
}
