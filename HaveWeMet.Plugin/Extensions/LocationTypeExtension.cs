using HaveWeMet.Data;

namespace HaveWeMet.Extensions;

public static class LocationTypeExtension
{
    public static bool IsDuty(this LocationType type) => type is LocationType.Content or LocationType.HighEndContent;

    public static bool IsDutyTerritory(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType.IsDuty();
}
