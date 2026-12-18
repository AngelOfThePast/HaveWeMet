using System.Globalization;
using System.Numerics;
using Dalamud.Utility;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class HuntTrainPlaces
{
    #region Methods

    public static string Zone(HuntTrainMark mark) =>
        Sheets.Locations.TryGetValue(mark.TerritoryId, out var location) ? location.GetName() : string.Empty;

    public static string Coordinates(HuntTrainMark mark)
    {
        if (Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(mark.TerritoryId)?.Map.ValueNullable is not { } map)
        {
            return string.Empty;
        }

        var coordinates = MapUtil.WorldToMap(new Vector2(mark.X, mark.Z), map);
        return string.Format(CultureInfo.CurrentCulture, "({0:0.0}, {1:0.0})", coordinates.X, coordinates.Y);
    }

    #endregion
}
