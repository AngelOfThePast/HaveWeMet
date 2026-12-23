using System.Collections.Generic;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class Roulettes
{
    #region Properties

    private static Dictionary<uint, string?> Names { get; } = [];

    #endregion

    #region Answers

    public static bool IsTracked(uint roulette_id) => Name(roulette_id) != null;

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
        var roulette = roulette_id == 0 ? null : Plugin.DataManager.GetExcelSheet<ContentRoulette>().GetRowOrDefault(roulette_id);
        var isTracked = roulette?.IsInDutyFinder == true && !roulette.Value.IsPvP && !roulette.Value.IsGoldSaucer;
        return isTracked ? roulette!.Value.Category.ExtractText() : null;
    }

    #endregion
}
