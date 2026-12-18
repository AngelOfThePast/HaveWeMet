using System.Collections.Generic;

namespace HaveWeMet.Models;

public class PlayerFilter
{
    #region Properties

    public List<int> FilterIds { get; set; } = null!;

    public List<string> FilterNames { get; set; } = null!;

    public int TotalFilters { get; set; }

    #endregion
}
