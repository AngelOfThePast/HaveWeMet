using System.Collections.Generic;

namespace HaveWeMet.Models;

public class FieldOpTrackingConfig
{
    public FieldOpTracking Tracking = FieldOpTracking.Instance;
    public bool TrackCriticalEngagements = true;
    public bool TrackNotoriousMonsters = true;
    public bool ShowDeaths;
    public List<int> DefaultGroupIds = [];
}
