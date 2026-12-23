using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class PvpModes
{
    #region Fields

    private const uint FrontlineUse = 18;
    private const uint CrystallineConflictUse = 28;
    private const uint CrystallineConflictCustomUse = 37;
    private const uint RivalWingsUse = 39;

    #endregion

    #region Properties

    public static PvpMode[] All { get; } = [PvpMode.CrystallineConflict, PvpMode.Frontline, PvpMode.RivalWings];

    #endregion

    #region Answers

    public static string Name(PvpMode mode)
    {
        return mode switch
        {
            PvpMode.CrystallineConflict => Language.CrystallineConflict,
            PvpMode.Frontline => Language.Frontlines,
            _ => Language.RivalWings,
        };
    }

    public static string WithRanked(string mode_name, bool is_ranked) => is_ranked ? string.Format(Language.RankedMode, mode_name) : mode_name;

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
