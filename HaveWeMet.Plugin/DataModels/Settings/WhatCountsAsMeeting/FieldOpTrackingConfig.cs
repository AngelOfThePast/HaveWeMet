using System.Collections.Generic;

namespace HaveWeMet;

public class FieldOpTrackingConfig
{
    #region Properties

    public FieldOpTracking Tracking { get; set; } = FieldOpTracking.Events;

    public bool TrackCriticalEngagements { get; set; } = true;

    public bool TrackNotoriousMonsters { get; set; } = true;

    public bool ShowDeaths { get; set; }

    public List<int> DefaultGroupIds { get; set; } = [];

    #endregion
}
