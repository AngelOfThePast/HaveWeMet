using System.Globalization;
using System.Numerics;
using Dalamud.Utility;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntTrainPlaces
{
    #region Methods

    public static string Zone(HuntTrainMark mark)
    {
        return Sheets.TerritoryLookup.TryGetValue(mark.TerritoryId, out var markTerritory) ? markTerritory.GetName() : string.Empty;
    }

    public static string Coordinates(HuntTrainMark mark)
    {
        if (Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(mark.TerritoryId)?.Map.ValueNullable is not { } markMap)
        {
            return string.Empty;
        }

        var coordinates = MapUtil.WorldToMap(new Vector2(mark.X, mark.Z), markMap);
        return string.Format(CultureInfo.CurrentCulture, "({0:0.0}, {1:0.0})", coordinates.X, coordinates.Y);
    }

    #endregion
}
