namespace HaveWeMet;

public static class LocationTypeExtensions
{
    #region Answers

    public static bool IsDuty(this LocationType type)
    {
        return type == LocationType.Content || type == LocationType.HighEndContent;
    }

    public static bool IsDutyTerritory(uint territory_id)
    {
        return Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) && foundTerritory.LocationType.IsDuty();
    }

    #endregion
}
