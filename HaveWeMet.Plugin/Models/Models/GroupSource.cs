using HaveWeMet.Data;

namespace HaveWeMet.Models;

public readonly record struct GroupSource(GroupSourceType Type, int SourceId)
{
    #region Fields

    public static readonly GroupSource Manual = new(GroupSourceType.Manual, 0);
    public static readonly GroupSource FieldOpsDefault = new(GroupSourceType.FieldOpsDefault, 0);
    public static readonly GroupSource PvpDefault = new(GroupSourceType.PvpDefault, 0);
    public static readonly GroupSource HuntDefault = new(GroupSourceType.HuntDefault, 0);
    public static readonly GroupSource FateDefault = new(GroupSourceType.FateDefault, 0);

    #endregion

    #region Methods

    public static GroupSource LocationDefault(LocationType locationType) => new(GroupSourceType.LocationDefault, (int)locationType);

    public static GroupSource DutyTypeDefault(DutyCategory type) => new(GroupSourceType.DutyTypeDefault, (int)type);

    public static GroupSource DutyDefault(uint territoryId) => new(GroupSourceType.DutyDefault, (int)territoryId);

    public static GroupSource FieldOpRaidDefault(uint raidId) => new(GroupSourceType.FieldOpRaidDefault, (int)raidId);

    public static GroupSource PvpModeDefault(PvpMode mode) => new(GroupSourceType.PvpModeDefault, (int)mode);

    public static GroupSource ClearedDuty(uint territoryId) => new(GroupSourceType.ClearedDuty, (int)territoryId);

    public static GroupSource SocialListDefault(int socialListId) => new(GroupSourceType.SocialListDefault, socialListId);

    public static GroupSource SocialListSync(int socialListId) => new(GroupSourceType.SocialListSync, socialListId);

    #endregion
}

public readonly record struct GroupAssignment(int CategoryId, GroupSource Source);
