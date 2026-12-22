namespace HaveWeMet;

public class Group
{
    #region Properties

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public long Created { get; set; }

    public long Updated { get; set; }

    public int Rank { get; set; }

    public PlayerConfig PlayerConfig { get; set; } = new(PlayerConfigType.Group);

    public int SocialListId { get; set; }

    public bool HasSettings { get; set; }

    #endregion

    #region Methods

    public bool IsDynamicGroup()
    {
        return this.SocialListId != 0;
    }

    #endregion
}
