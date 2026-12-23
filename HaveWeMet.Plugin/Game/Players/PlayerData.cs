using System.Numerics;

namespace HaveWeMet;

public class PlayerData
{
    #region Properties

    public uint ClassJob { get; set; }

    public string CompanyTag { get; set; } = string.Empty;

    public byte[]? Customize { get; set; }

    public uint HomeWorld { get; set; }

    public uint EntityId { get; set; }

    public ulong GameObjectId { get; set; }

    public bool IsDead { get; set; }

    public byte Level { get; set; }

    public string Name { get; set; } = string.Empty;

    public ulong ContentId { get; set; }

    public Vector3 Position { get; set; }

    public uint[] StatusIds { get; set; } = [];

    public bool IsOutOfSight { get; set; }

    #endregion

    #region Answers

    // Only checks that there is a name. IsValidCharacterName() is stricter.
    public bool IsValid()
    {
        var hasWorld = this.HomeWorld != 0 && this.HomeWorld != ushort.MaxValue;
        return hasWorld && this.ContentId > 0 && !string.IsNullOrEmpty(this.Name) && this.ClassJob != 0 && this.EntityId != uint.MaxValue;
    }

    #endregion
}
