namespace HaveWeMet.Models;

public class Category
{
    #region Properties

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public long Created { get; set; }

    public long Updated { get; set; }

    public int Rank { get; set; }

    public PlayerConfig PlayerConfig { get; set; } = new(PlayerConfigType.Category);

    public int SocialListId { get; set; }

    public bool HasSettings { get; set; }

    #endregion

    #region Methods

    public bool IsDynamicCategory()
    {
        return SocialListId != 0;
    }

    #endregion
}
