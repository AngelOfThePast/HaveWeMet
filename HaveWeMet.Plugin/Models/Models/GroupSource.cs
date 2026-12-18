
namespace HaveWeMet;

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

    public static GroupSource LocationDefault(LocationType location_type)
    {
        return new(GroupSourceType.LocationDefault, (int)location_type);
    }

    public static GroupSource DutyTypeDefault(DutyCategory type)
    {
        return new(GroupSourceType.DutyTypeDefault, (int)type);
    }

    public static GroupSource DutyDefault(uint territory_id)
    {
        return new(GroupSourceType.DutyDefault, (int)territory_id);
    }

    public static GroupSource FieldOpRaidDefault(uint raid_id)
    {
        return new(GroupSourceType.FieldOpRaidDefault, (int)raid_id);
    }

    public static GroupSource PvpModeDefault(PvpMode mode)
    {
        return new(GroupSourceType.PvpModeDefault, (int)mode);
    }

    public static GroupSource ClearedDuty(uint territory_id)
    {
        return new(GroupSourceType.ClearedDuty, (int)territory_id);
    }

    public static GroupSource SocialListDefault(int social_list_id)
    {
        return new(GroupSourceType.SocialListDefault, social_list_id);
    }

    public static GroupSource SocialListSync(int social_list_id)
    {
        return new(GroupSourceType.SocialListSync, social_list_id);
    }

    #endregion
}

public readonly record struct GroupAssignment(int CategoryId, GroupSource Source);
