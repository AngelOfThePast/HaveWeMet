using System.Collections.Generic;

namespace HaveWeMet.Models;

public class PvpTrackingConfig
{
    #region Fields

    public PvpTracking Tracking = PvpTracking.Match;
    public bool ShowKda = true;
    public bool ShowMatchResult = true;
    public bool ShowMatchStatistics = true;
    public bool ShowMedals = true;
    public bool SplitModesByMap = true;
    public List<int> DefaultGroupIds = [];
    public Dictionary<PvpMode, PvpSettingsLayer> ModeSettings = [];

    #endregion
}
