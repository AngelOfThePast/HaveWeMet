using Dalamud.Utility;

namespace HaveWeMet;

public class LocalPlayerData
{
    #region Properties

    public ulong ContentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint HomeWorld { get; set; }

    public byte[]? Customize { get; set; }

    #endregion

    #region Answers

    public bool IsValid()
    {
        return this.ContentId != 0 && this.HomeWorld != 0 && this.Name.IsValidCharacterName();
    }

    #endregion
}
