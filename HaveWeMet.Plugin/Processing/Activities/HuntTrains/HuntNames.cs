using System;
using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntNames
{
    #region Fields

    public const string SRank = "S Rank";
    public const string Train = "Hunt Train";
    public const string Trains = "Hunt Trains";
    public const string SRanks = "S Ranks";
    private const string ComboTrain = "Combo Train";
    private const string TrainSuffix = "Train";
    private const string MarkJoiner = " and ";
    private const string TrainFormat = "{0} Train";

    #endregion

    #region Properties

    private static string[] Expansions { get; } = ["ARR", "HW", "SB", "ShB", "EW", "DT"];

    #endregion

    #region Answers

    public static bool IsTrain(string? label)
    {
        return string.IsNullOrEmpty(label) || label.EndsWith(TrainSuffix, StringComparison.Ordinal) || label == Trains;
    }

    public static string SRankOf(IEnumerable<(uint MarkId, HuntRank Rank)> marks)
    {
        var names = marks.Where(m => m.Rank == HuntRank.S || m.Rank == HuntRank.SS)
                         .Select(m => HuntMarks.Name(m.MarkId))
                         .Distinct()
                         .ToList();
        return names.Count == 0 ? SRank : string.Join(MarkJoiner, names);
    }

    public static string TrainOf(IEnumerable<uint> mark_territory_ids)
    {
        var expansions = mark_territory_ids.Select(ExpansionOf)
                                           .Distinct()
                                           .ToList();
        if (expansions.Count != 1)
        {
            return expansions.Count == 0 ? Train : ComboTrain;
        }

        return string.Format(TrainFormat, ExpansionName(expansions[0]));
    }

    private static string ExpansionName(int expansion)
    {
        return expansion < Expansions.Length ? Expansions[expansion] : Plugin.DataManager.GetExcelSheet<ExVersion>().GetRow((uint)expansion).Name.ExtractText();
    }

    private static int ExpansionOf(uint territory_id)
    {
        return (int)(Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.ExVersion.RowId ?? 0);
    }

    #endregion
}
