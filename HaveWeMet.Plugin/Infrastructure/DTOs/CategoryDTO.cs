using FluentDapperLite.Repository;

namespace HaveWeMet;

public class CategoryDTO : DTO
{
    #region Properties

    public string name { get; set; } = string.Empty;

    public int rank { get; set; }

    public int social_list_id { get; set; }

    public bool has_settings { get; set; }

    #endregion
}
