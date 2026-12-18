namespace HaveWeMet;

public class Tag
{
    #region Properties

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public long Created { get; set; }

    public long Updated { get; set; }

    public uint Color { get; set; } = 5;

    public string Description { get; set; } = string.Empty;

    public TagIconType IconType { get; set; }

    public uint IconId { get; set; }

    public TagType Type { get; set; }

    public uint GameId { get; set; }

    public bool IsHidden { get; set; }

    public bool IsDefault { get; set; }

    #endregion

    #region Methods

    public Tag Clone()
    {
        return (Tag)this.MemberwiseClone();
    }

    #endregion
}
