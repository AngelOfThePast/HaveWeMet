using Dalamud.Utility;

namespace HaveWeMet;

/// <summary>
/// Subset of key properties from local player for eventing.
/// </summary>
public class LocalPlayerData
{
    #region Fields

    /// <summary>
    /// The content ID of the local character.
    /// </summary>
    public ulong ContentId;
    /// <summary>
    /// Player Name.
    /// </summary>
    public string Name = string.Empty;
    /// <summary>
    /// Player HomeWorld ID.
    /// </summary>
    public uint HomeWorld;
    /// <summary>
    /// Player Customize Array.
    /// </summary>
    public byte[]? Customize;

    #endregion

    #region Methods

    /// <summary>
    /// Validate if local player is valid.
    /// </summary>
    /// <returns>Indicator if local player is valid.</returns>
    public bool IsValid()
    {
        return this.ContentId != 0 &&
               this.Name.IsValidCharacterName() &&
               this.HomeWorld != 0;
    }

    #endregion
}
