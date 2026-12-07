using HaveWeMet.Data;

namespace HaveWeMet.Models;

public readonly record struct GroupSource(GroupSourceType Type, int SourceId)
{
    public static readonly GroupSource Manual = new(GroupSourceType.Manual, 0);

    public static GroupSource LocationDefault(LocationType locationType) => new(GroupSourceType.LocationDefault, (int)locationType);

    public static GroupSource DutyTypeDefault(DutyCategory type) => new(GroupSourceType.DutyTypeDefault, (int)type);

    public static GroupSource DutyDefault(uint territoryId) => new(GroupSourceType.DutyDefault, (int)territoryId);

    public static GroupSource FieldOpRaidDefault(uint raidId) => new(GroupSourceType.FieldOpRaidDefault, (int)raidId);

    public static GroupSource ClearedDuty(uint territoryId) => new(GroupSourceType.ClearedDuty, (int)territoryId);

    public static GroupSource SocialListDefault(int socialListId) => new(GroupSourceType.SocialListDefault, socialListId);

    public static GroupSource SocialListSync(int socialListId) => new(GroupSourceType.SocialListSync, socialListId);
}

public readonly record struct GroupAssignment(int CategoryId, GroupSource Source);
