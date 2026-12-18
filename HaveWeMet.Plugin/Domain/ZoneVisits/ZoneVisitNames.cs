using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public static class ZoneVisitNames
{
    #region Methods

    public static string Name(uint territoryId, int? ward)
    {
        var zone = Sheets.Locations.TryGetValue(territoryId, out var location) ? location.GetName() : territoryId.ToString();
        return ward is { } number ? $"{zone} Ward {number}" : zone;
    }

    #endregion
}
