using System.Collections.Generic;
using System.Linq;
using Dapper.Contrib.Extensions;

namespace HaveWeMet;

public class SocialList
{
    #region Fields

    public readonly Dictionary<ushort, long> PageLastUpdated = new();

    #endregion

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

    public bool SyncWithCategory { get; set; }

    public List<int> DefaultCategoryIds { get; set; } = [];

    #endregion

    #region Methods

    public long GetLastUpdated()
    {
        // only free company uses multiple pages
        if (this.ListType == SocialListType.FreeCompany)
        {
            return this.PageLastUpdated.Count == 0 ? 0 : this.PageLastUpdated.Values.Min();
        }

        return this.Updated;
    }

    #endregion
}
