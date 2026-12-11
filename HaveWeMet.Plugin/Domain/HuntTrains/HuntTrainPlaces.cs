using System.Globalization;
using System.Numerics;
using Dalamud.Utility;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class HuntTrainPlaces
{
    public static string Describe(HuntTrainMark mark)
    {
        var zone = Sheets.Locations.TryGetValue(mark.TerritoryId, out var location) ? location.GetName() : string.Empty;
        if (Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(mark.TerritoryId)?.Map.ValueNullable is not { } map)
            return zone;

        var coordinates = MapUtil.WorldToMap(new Vector2(mark.X, mark.Z), map);
        return string.Format(CultureInfo.CurrentCulture, "{0} ({1:0.0}, {2:0.0})", zone, coordinates.X, coordinates.Y);
    }
}
