using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class PlayerCategoryDTO : DTO
{
    public int player_id { get; set; }

    public int category_id { get; set; }
}
