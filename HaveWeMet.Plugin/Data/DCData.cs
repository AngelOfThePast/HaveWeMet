namespace HaveWeMet.Data;

/// <summary>
/// DataCenter data.
/// </summary>
public class DCData
{
    #region Properties

    /// <summary>
    /// Gets or sets data center id.
    /// </summary>
    public uint Id { get; set; }

    /// <summary>
    /// Gets data center name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    #endregion
}
