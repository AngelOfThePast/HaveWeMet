
namespace HaveWeMet;

public static class ZoneVisitNames
{
    #region Methods

    public static string Name(uint territory_id, int? ward)
    {
        var zone = Sheets.Locations.TryGetValue(territory_id, out var location) ? location.GetName() : territory_id.ToString();
        return ward is { } number ? $"{zone} Ward {number}" : zone;
    }

    #endregion
}
