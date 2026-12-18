using System.Collections.Generic;

namespace HaveWeMet;

public class EncounterDataActionOptions
{
    #region Properties

    public List<DutyCategory> DeleteCategories { get; set; } = [];

    public bool KeepEncountersFromLast90Days { get; set; } = true;

    public bool DeletePlayersLeftWithoutEncounters { get; set; }

    #endregion
}
