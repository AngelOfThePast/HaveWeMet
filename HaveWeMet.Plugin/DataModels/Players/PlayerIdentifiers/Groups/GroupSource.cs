namespace HaveWeMet;

public readonly record struct GroupSource(GroupSourceType Type, int SourceId)
{
    #region Properties

    public static GroupSource Manual { get; } = new(GroupSourceType.Manual, 0);
    public static GroupSource FieldOpsDefault { get; } = new(GroupSourceType.FieldOpsDefault, 0);
    public static GroupSource PvpDefault { get; } = new(GroupSourceType.PvpDefault, 0);
    public static GroupSource HuntDefault { get; } = new(GroupSourceType.HuntDefault, 0);
    public static GroupSource FateDefault { get; } = new(GroupSourceType.FateDefault, 0);

    #endregion

    #region Answers

    public static GroupSource LocationDefault(LocationType location_type) => new(GroupSourceType.LocationDefault, (int)location_type);

    public static GroupSource DutyTypeDefault(DutyCategory type) => new(GroupSourceType.DutyTypeDefault, (int)type);

    public static GroupSource DutyDefault(uint territory_id) => new(GroupSourceType.DutyDefault, (int)territory_id);

    public static GroupSource FieldOpRaidDefault(uint raid_id) => new(GroupSourceType.FieldOpRaidDefault, (int)raid_id);

    public static GroupSource PvpModeDefault(PvpMode mode) => new(GroupSourceType.PvpModeDefault, (int)mode);

    public static GroupSource ClearedDuty(uint territory_id) => new(GroupSourceType.ClearedDuty, (int)territory_id);

    public static GroupSource SocialListDefault(int social_list_id) => new(GroupSourceType.SocialListDefault, social_list_id);

    public static GroupSource SocialListSync(int social_list_id) => new(GroupSourceType.SocialListSync, social_list_id);

    #endregion
}

public readonly record struct GroupAssignment(int GroupId, GroupSource Source);
