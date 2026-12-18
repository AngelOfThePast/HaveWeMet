using System.Collections.Generic;

namespace HaveWeMet.Models;

public class FieldOpTrackingConfig
{
    #region Fields

    public FieldOpTracking Tracking = FieldOpTracking.Events;
    public bool TrackCriticalEngagements = true;
    public bool TrackNotoriousMonsters = true;
    public bool ShowDeaths;
    public List<int> DefaultGroupIds = [];

    #endregion
}
