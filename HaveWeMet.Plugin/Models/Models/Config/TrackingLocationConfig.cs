using System.Collections.Generic;

namespace HaveWeMet.Models;

public class TrackingLocationConfig
{
    public bool AddPlayers = true;
    public bool AddEncounters = true;
    public bool TrackClears;
    public bool TrackDeaths;
    public List<int> DefaultCategoryIds = [];
}
