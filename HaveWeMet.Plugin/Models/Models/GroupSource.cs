using HaveWeMet.Data;

namespace HaveWeMet.Models;

public readonly record struct GroupSource(GroupSourceType Type, int SourceId)
{
    public static readonly GroupSource Manual = new(GroupSourceType.Manual, 0);

    public static GroupSource LocationDefault(LocationType locationType) => new(GroupSourceType.LocationDefault, (int)locationType);

    public static GroupSource SocialListDefault(int socialListId) => new(GroupSourceType.SocialListDefault, socialListId);

    public static GroupSource SocialListSync(int socialListId) => new(GroupSourceType.SocialListSync, socialListId);
}

public readonly record struct GroupAssignment(int CategoryId, GroupSource Source);
