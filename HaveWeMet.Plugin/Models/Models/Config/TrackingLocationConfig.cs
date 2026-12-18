using System.Collections.Generic;

namespace HaveWeMet.Models;

public class TrackingLocationConfig
{
    #region Fields

    public bool AddPlayers = true;
    public bool AddEncounters = true;
    public bool ShowClears;
    public bool ShowDeaths;
    public List<int> DefaultCategoryIds = [];

    #endregion
}
