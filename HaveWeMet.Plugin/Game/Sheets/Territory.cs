namespace HaveWeMet;

public class Territory
{
    #region Properties

    public uint TerritoryId { get; set; }

    public string TerritoryName { get; set; } = string.Empty;

    public uint ContentId { get; set; }

    public string ContentName { get; set; } = string.Empty;

    public LocationType LocationType { get; set; }

    #endregion

    #region Answers

    public bool InContent() => this.ContentId != 0;

    public string GetName() => this.InContent() ? this.ContentName : this.TerritoryName;

    #endregion
}

public enum LocationType
{
    None,

    Overworld,

    Content,

    HighEndContent,
}
