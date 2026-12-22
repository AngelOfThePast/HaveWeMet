namespace HaveWeMet;

// ReSharper disable ConditionIsAlwaysTrueOrFalse
public class PlayerData
{
    #region Fields

    public uint ClassJob;
    public string CompanyTag = null!;
    public byte[]? Customize;
    public uint HomeWorld;
    public uint EntityId;
    public ulong GameObjectId;
    public bool IsDead;
    public bool IsLocalPlayer;
    public byte Level;
    public string Name = null!;
    public ulong ContentId;
    public System.Numerics.Vector3 Position;
    public uint[] StatusIds = [];
    public bool IsOutOfSight;

    #endregion

    #region Methods

    // Only checks that there is a name. IsValidCharacterName() is stricter.
    public bool IsValid()
    {
        return this.ContentId > 0 &&
               !string.IsNullOrEmpty(this.Name) &&
               this.HomeWorld != ushort.MaxValue &&
               this.HomeWorld != 0 &&
               this.ClassJob != 0 &&
               this.EntityId >= 0 &&
               this.EntityId != uint.MaxValue;
    }

    #endregion
}
