using System.Collections.Generic;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class PvpModes
{
    #region Fields

    private const uint FrontlineUse = 18;
    private const uint CrystallineConflictUse = 28;
    private const uint CrystallineConflictCustomUse = 37;
    private const uint RivalWingsUse = 39;
    public static readonly PvpMode[] All = [PvpMode.CrystallineConflict, PvpMode.Frontline, PvpMode.RivalWings];
    private static readonly Dictionary<PvpMode, string> Names = new()
    {
        [PvpMode.CrystallineConflict] = "Crystalline Conflict",
        [PvpMode.Frontline] = "Frontlines",
        [PvpMode.RivalWings] = "Rival Wings",
    };

    #endregion

    #region Methods

    public static string Name(PvpMode mode)
    {
        return Names[mode];
    }

    public static string WithRanked(string mode_name, bool is_ranked)
    {
        return is_ranked ? $"{mode_name} (Ranked)" : mode_name;
    }

    public static PvpMode? Of(uint territory_id)
    {
        return Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.TerritoryIntendedUse.RowId switch
        {
            FrontlineUse => PvpMode.Frontline,
            CrystallineConflictUse or CrystallineConflictCustomUse => PvpMode.CrystallineConflict,
            RivalWingsUse => PvpMode.RivalWings,
            _ => null,
        };
    }

    #endregion
}
