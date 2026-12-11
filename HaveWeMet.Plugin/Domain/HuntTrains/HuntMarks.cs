using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public enum HuntRank : byte
{
    A = 2,
    S = 3,
}

public readonly record struct HuntMarkInfo(uint MarkId, HuntRank Rank);

public static class HuntMarks
{
    private static Dictionary<uint, HuntMarkInfo>? MarksByBaseId;

    public static HuntMarkInfo? Of(uint baseId) =>
        Load().TryGetValue(baseId, out var mark) ? mark : null;

    public static string Name(uint markId) =>
        Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(markId) is { } mark
            ? DefaultTagCatalog.CapitalizeFirst(mark.BNpcName.Value.Singular.ExtractText())
            : $"Hunt Mark {markId}";

    public static HuntRank? RankOf(uint markId) =>
        Plugin.DataManager.GetExcelSheet<NotoriousMonster>().GetRowOrDefault(markId) is { } mark && IsTrainRank(mark.Rank) ? (HuntRank)mark.Rank : null;

    private static Dictionary<uint, HuntMarkInfo> Load() =>
        MarksByBaseId ??= Plugin.DataManager.GetExcelSheet<NotoriousMonster>()
            .Where(mark => mark.BNpcBase.RowId != 0 && IsTrainRank(mark.Rank))
            .GroupBy(mark => mark.BNpcBase.RowId)
            .ToDictionary(group => group.Key, group => new HuntMarkInfo(group.First().RowId, (HuntRank)group.First().Rank));

    private static bool IsTrainRank(byte rank) => rank is (byte)HuntRank.A or (byte)HuntRank.S;
}
