
namespace HaveWeMet;

public static class ZoneVisitNames
{
    #region Methods

    public static string Name(uint territory_id, int? ward)
    {
        var zone = Sheets.TerritoryLookup.TryGetValue(territory_id, out var visitedTerritory) ? visitedTerritory.GetName() : territory_id.ToString();
        return ward is { } wardNumber ? $"{zone} Ward {wardNumber}" : zone;
    }

    #endregion
}
