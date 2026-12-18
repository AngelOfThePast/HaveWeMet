using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class TagDTO : DTO
{
    #region Properties

    public string name { get; set; } = string.Empty;

    public uint color { get; set; } = 5;

    public string description { get; set; } = string.Empty;

    public int icon_type { get; set; }

    public long icon_id { get; set; }

    public int type { get; set; }

    public long game_id { get; set; }

    public bool is_hidden { get; set; }

    public bool is_default { get; set; }

    #endregion
}
