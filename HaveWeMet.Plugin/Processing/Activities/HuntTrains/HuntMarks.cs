using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntMarks
{
    #region Fields

    private const byte SheetB = 1;
    private const byte SheetA = 2;
    private const byte SheetS = 3;

    #endregion

    #region Properties

    private static Dictionary<uint, HuntMarkInfo>? MarksByBaseId { get; set; }
    private static Dictionary<uint, HuntRank>? RanksByMarkId { get; set; }

    #endregion

    #region Answers

    public static HuntMarkInfo? Of(uint base_id) => Load().TryGetValue(base_id, out var mark) ? mark : null;

    public static string Name(uint mark_id)
    {
        var mark = Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(mark_id);
        return mark == null ? string.Format(Language.UnknownHuntMark, mark_id) : DefaultTagCatalog.CapitalizeFirst(mark.Value.BNpcName.Value.Singular.ExtractText());
    }

    public static uint NameId(uint mark_id) => Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(mark_id)?.BNpcName.RowId ?? 0;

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

        var notoriousMonsters = Plugin.DataManager.GetExcelSheet<NotoriousMonster>().OrderBy(m => m.RowId)
                                                                                    .ToList();

        var ranks = new Dictionary<uint, HuntRank>();
        for (var index = 0; index < notoriousMonsters.Count; index++)
        {
            var mark = notoriousMonsters[index];
            if (mark.Rank == SheetA)
            {
                ranks[mark.RowId] = HuntRank.A;
            }
            else if (mark.Rank == SheetS)
            {
                ranks[mark.RowId] = MarkMinionsBefore(notoriousMonsters, index, ranks) ? HuntRank.SS : HuntRank.S;
            }
        }

        RanksByMarkId = ranks;

        MarksByBaseId = notoriousMonsters.Where(m => m.BNpcBase.RowId != 0 && ranks.ContainsKey(m.RowId))
                                         .DistinctBy(m => m.BNpcBase.RowId)
                                         .ToDictionary(m => m.BNpcBase.RowId, m => new HuntMarkInfo(m.RowId, ranks[m.RowId]));
        return MarksByBaseId;
    }

    private static bool MarkMinionsBefore(List<NotoriousMonster> notorious_monsters, int ss_index, Dictionary<uint, HuntRank> ranks)
    {
        var hasMinions = false;
        for (var index = ss_index - 1; index >= 0 && notorious_monsters[index].Rank == SheetB; index--)
        {
            ranks[notorious_monsters[index].RowId] = HuntRank.Minion;
            hasMinions = true;
        }

        return hasMinions;
    }

    #endregion
}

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

    public bool IsSRankFamily => this.Rank != HuntRank.A;

    #endregion
}
