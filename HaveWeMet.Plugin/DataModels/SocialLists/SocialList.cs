using System.Collections.Generic;

namespace HaveWeMet;

public class SocialList
{
    #region Properties

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public ulong ContentId { get; set; }

    public SocialListType ListType { get; set; }

    public ushort ListNumber { get; set; }

    public uint DataCenterId { get; set; }

    public ushort PageCount { get; set; }

    public bool AddPlayers { get; set; }

    public bool SyncWithGroup { get; set; }

    public List<int> DefaultGroupIds { get; set; } = [];

    public Dictionary<ushort, long> PageLastUpdated { get; init; } = [];

    #endregion
}
