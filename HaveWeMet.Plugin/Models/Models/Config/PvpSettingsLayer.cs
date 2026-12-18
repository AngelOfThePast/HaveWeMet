using System.Collections.Generic;

namespace HaveWeMet.Models;

public class PvpSettingsLayer
{
    #region Properties

    public PvpTracking? Tracking { get; set; }

    public bool? ShowKda { get; set; }

    public bool? ShowMatchResult { get; set; }

    public bool? ShowMatchStatistics { get; set; }

    public bool? ShowMedals { get; set; }

    public List<int>? DefaultGroupIds { get; set; }

    public bool IsEmpty => Tracking == null && ShowKda == null && ShowMatchResult == null && ShowMatchStatistics == null && ShowMedals == null && DefaultGroupIds == null;

    #endregion
}
