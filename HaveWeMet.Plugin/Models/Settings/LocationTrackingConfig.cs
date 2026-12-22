using System.Collections.Generic;

namespace HaveWeMet;

public class LocationTrackingConfig
{
    #region Fields

    public bool AddPlayers = true;
    public bool AddEncounters = true;
    public bool ShowClears;
    public bool ShowDeaths;
    public List<int> DefaultCategoryIds = [];

    #endregion
}
