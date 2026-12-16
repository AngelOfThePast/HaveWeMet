using System.Collections.Generic;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class Roulettes
{
    private static readonly Dictionary<uint, string?> Names = [];

    public static bool IsTracked(uint rouletteId) => Name(rouletteId) != null;

    public static string? Name(uint rouletteId)
    {
        if (!Names.TryGetValue(rouletteId, out var name))
            Names[rouletteId] = name = ReadName(rouletteId);

        return name;
    }

    private static string? ReadName(uint rouletteId)
    {
        if (rouletteId == 0 || Plugin.DataManager.GetExcelSheet<ContentRoulette>().GetRowOrDefault(rouletteId) is not { IsInDutyFinder: true, IsPvP: false, IsGoldSaucer: false } roulette)
            return null;

        return roulette.Category.ExtractText();
    }
}
