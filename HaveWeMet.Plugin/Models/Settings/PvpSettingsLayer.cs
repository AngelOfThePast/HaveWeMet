using System.Collections.Generic;

namespace HaveWeMet;

public class PvpSettingsLayer
{
    #region Properties

    public PvpTracking? Tracking { get; set; }

    public bool? ShowKda { get; set; }

    public bool? ShowMatchResult { get; set; }

    public bool? ShowMatchStatistics { get; set; }

    public bool? ShowMedals { get; set; }

    public List<int>? DefaultGroupIds { get; set; }

    public bool IsEmpty => this.Tracking == null &&
                           this.ShowKda == null &&
                           this.ShowMatchResult == null &&
                           this.ShowMatchStatistics == null &&
                           this.ShowMedals == null &&
                           this.DefaultGroupIds == null;

    #endregion
}
