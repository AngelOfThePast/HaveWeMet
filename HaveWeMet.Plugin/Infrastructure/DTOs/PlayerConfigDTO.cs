using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerConfigDTO : DTO
{
    #region Properties

    public PlayerConfigType player_config_type { get; set; }

    public string player_list_name_color { get; set; } = string.Empty;

    public string player_list_icons { get; set; } = string.Empty;

    public string nameplate_mark { get; set; } = string.Empty;

    public string nameplate_mark_placement { get; set; } = string.Empty;

    public string nameplate_color { get; set; } = string.Empty;

    public string nameplate_use_color { get; set; } = string.Empty;

    public int? player_id { get; set; }

    public int? category_id { get; set; }

    #endregion
}
