using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerFilterChoices
{
    #region Properties

    public List<int> FilterIds { get; set; } = [];

    public List<string> FilterNames { get; set; } = [];

    public int TotalFilters { get; set; }

    #endregion
}
