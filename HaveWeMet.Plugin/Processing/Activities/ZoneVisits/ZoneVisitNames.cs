namespace HaveWeMet;

public static class ZoneVisitNames
{
    #region Answers

    public static string Name(uint territory_id, int? ward)
    {
        var zoneName = Sheets.TerritoryLookup.TryGetValue(territory_id, out var visitedTerritory) ? visitedTerritory.GetName() : territory_id.ToString();
        return ward == null ? zoneName : string.Format(Language.ZoneWithWard, zoneName, ward);
    }

    #endregion
}
