using System.Collections.Generic;

namespace HaveWeMet.Models;

public class PvpTrackingConfig
{
    public PvpTracking Tracking = PvpTracking.Match;
    public bool ShowKda = true;
    public bool ShowMatchResult = true;
    public bool ShowMatchStatistics = true;
    public List<int> DefaultGroupIds = [];
    public Dictionary<PvpMode, PvpSettingsLayer> ModeSettings = [];
}
