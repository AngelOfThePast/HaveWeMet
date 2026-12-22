using Dalamud.Utility;

namespace HaveWeMet;

public class LocalPlayerData
{
    #region Fields

    public ulong ContentId;
    public string Name = string.Empty;
    public uint HomeWorld;
    public byte[]? Customize;

    #endregion

    #region Methods

    public bool IsValid()
    {
        return this.ContentId != 0 &&
               this.Name.IsValidCharacterName() &&
               this.HomeWorld != 0;
    }

    #endregion
}
