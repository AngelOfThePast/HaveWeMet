
namespace HaveWeMet;

public static class LocationTypeExtension
{
    #region Methods

    public static bool IsDuty(this LocationType type)
    {
        return type is LocationType.Content or LocationType.HighEndContent;
    }

    public static bool IsDutyTerritory(uint territory_id)
    {
        return Sheets.Locations.TryGetValue(territory_id, out var location) &&
               location.LocationType.IsDuty();
    }

    #endregion
}
