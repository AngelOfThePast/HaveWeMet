using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public enum HuntRank : byte
{
    Minion = 1,
    A = 2,
    S = 3,
    SS = 4,
}

public readonly record struct HuntMarkInfo(uint MarkId, HuntRank Rank)
{
    #region Properties

    public bool IsSRankFamily => this.Rank is HuntRank.S or HuntRank.SS or HuntRank.Minion;

    #endregion
}

public static class HuntMarks
{
    #region Fields

    private const byte SheetB = 1;
    private const byte SheetA = 2;
    private const byte SheetS = 3;
    private static Dictionary<uint, HuntMarkInfo>? MarksByBaseId;
    private static Dictionary<uint, HuntRank>? RanksByMarkId;

    #endregion

    #region Methods

    public static HuntMarkInfo? Of(uint base_id)
    {
        return Load().TryGetValue(base_id, out var mark) ? mark : null;
    }

    public static string Name(uint mark_id)
    {
        return Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(mark_id) is { } mark
            ? DefaultTagCatalog.CapitalizeFirst(mark.BNpcName.Value.Singular.ExtractText())
            : $"Hunt Mark {mark_id}";
    }

    public static uint NameId(uint mark_id)
    {
        return Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(mark_id)?.BNpcName.RowId ?? 0;
    }

    public static HuntRank? RankOf(uint mark_id)
    {
        Load();
        return RanksByMarkId!.TryGetValue(mark_id, out var rank) ? rank : null;
    }

    private static Dictionary<uint, HuntMarkInfo> Load()
    {
        if (MarksByBaseId != null)
        {
            return MarksByBaseId;
        }

        var rows = Plugin.DataManager.GetExcelSheet<NotoriousMonster>().OrderBy(m => m.RowId)
                                                                       .ToList();
        RanksByMarkId = Classify(rows);
        MarksByBaseId = rows
            .Where(m => m.BNpcBase.RowId != 0 &&
                        RanksByMarkId.ContainsKey(m.RowId))
            .GroupBy(m => m.BNpcBase.RowId)
            .ToDictionary(g => g.Key, g => new HuntMarkInfo(g.First()
                                                             .RowId, RanksByMarkId[g.First()
                                                                                    .RowId]));
        return MarksByBaseId;
    }

    private static Dictionary<uint, HuntRank> Classify(List<NotoriousMonster> rows)
    {
        var ranks = new Dictionary<uint, HuntRank>();
        for (var index = 0; index < rows.Count; index++)
        {
            var rank = rows[index].Rank;
            if (rank == SheetA)
            {
                ranks[rows[index].RowId] = HuntRank.A;
            }
            else if (rank == SheetS)
            {
                ranks[rows[index].RowId] = MarkMinionsBefore(rows, index, ranks) ? HuntRank.SS : HuntRank.S;
            }
        }

        return ranks;
    }

    private static bool MarkMinionsBefore(List<NotoriousMonster> rows, int ss_index, Dictionary<uint, HuntRank> ranks)
    {
        var hasMinions = false;
        for (var index = ss_index - 1; index >= 0 &&
                                       rows[index].Rank == SheetB; index--)
        {
            ranks[rows[index].RowId] = HuntRank.Minion;
            hasMinions = true;
        }

        return hasMinions;
    }

    #endregion
}
