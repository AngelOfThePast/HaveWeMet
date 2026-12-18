using System.Collections.Generic;
using Lumina.Excel.Sheets;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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

    public static string Name(PvpMode mode) => Names[mode];

    public static string WithRanked(string name, bool isRanked) => isRanked ? $"{name} (Ranked)" : name;

    public static PvpMode? Of(uint territoryId) =>
        Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.TerritoryIntendedUse.RowId switch
        {
            FrontlineUse => PvpMode.Frontline,
            CrystallineConflictUse or CrystallineConflictCustomUse => PvpMode.CrystallineConflict,
            RivalWingsUse => PvpMode.RivalWings,
            _ => null,
        };

    #endregion
}
