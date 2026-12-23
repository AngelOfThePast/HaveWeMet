using System.Collections.Generic;

namespace HaveWeMet;

public class LocationTrackingConfig
{
    #region Properties

    public bool AddPlayers { get; set; } = true;

    public bool AddEncounters { get; set; } = true;

    public bool ShowClears { get; set; }

    public bool ShowDeaths { get; set; }

    public List<int> DefaultCategoryIds { get; set; } = [];

    #endregion
}
