namespace HaveWeMet;

public enum LocationType
{
    // No place at all, like the character select screen.
    None,

    Overworld,

    Content,

    HighEndContent,
}

public class Territory
{
    #region Properties

    public uint TerritoryId { get; set; }

    public string TerritoryName { get; set; } = string.Empty;

    public uint ContentId { get; set; }

    public string ContentName { get; set; } = string.Empty;

    public LocationType LocationType { get; set; }

    #endregion

    #region Methods

    public bool InContent()
    {
        return this.ContentId != 0;
    }

    public string GetName()
    {
        return !this.InContent() ? this.TerritoryName : this.ContentName;
    }

    #endregion
}
