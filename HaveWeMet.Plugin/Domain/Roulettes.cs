using System.Collections.Generic;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class Roulettes
{
    #region Fields

    private static readonly Dictionary<uint, string?> Names = [];

    #endregion

    #region Methods

    public static bool IsTracked(uint roulette_id)
    {
        return Name(roulette_id) != null;
    }

    public static string? Name(uint roulette_id)
    {
        if (!Names.TryGetValue(roulette_id, out var rouletteName))
        {
            Names[roulette_id] = rouletteName = ReadName(roulette_id);
        }

        return rouletteName;
    }

    private static string? ReadName(uint roulette_id)
    {
        if (roulette_id == 0 ||
            Plugin.DataManager.GetExcelSheet<ContentRoulette>().GetRowOrDefault(roulette_id) is not { IsInDutyFinder: true, IsPvP: false, IsGoldSaucer: false } roulette)
        {
            return null;
        }

        return roulette.Category.ExtractText();
    }

    #endregion
}
