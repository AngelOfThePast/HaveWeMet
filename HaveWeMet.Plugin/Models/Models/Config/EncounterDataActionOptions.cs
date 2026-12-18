using System.Collections.Generic;

namespace HaveWeMet.Models;

public class EncounterDataActionOptions
{
    public List<DutyCategory> DeleteCategories { get; set; } = [];
    public bool KeepEncountersFromLast90Days { get; set; } = true;
    public bool DeletePlayersLeftWithoutEncounters { get; set; }
}
