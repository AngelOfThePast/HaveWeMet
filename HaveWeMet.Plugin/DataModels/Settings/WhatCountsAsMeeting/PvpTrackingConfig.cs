using System.Collections.Generic;

namespace HaveWeMet;

public class PvpTrackingConfig
{
    #region Properties

    public PvpTracking Tracking { get; set; } = PvpTracking.Match;

    public bool ShowKda { get; set; } = true;

    public bool ShowMatchResult { get; set; } = true;

    public bool ShowMatchStatistics { get; set; } = true;

    public bool ShowMedals { get; set; } = true;

    public bool SplitModesByMap { get; set; } = true;

    public List<int> DefaultGroupIds { get; set; } = [];

    public Dictionary<PvpMode, PvpSettingsLayer> ModeSettings { get; set; } = [];

    #endregion
}
