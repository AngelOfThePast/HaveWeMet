using System;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntDescriptions
{
    #region Properties

    private static string[] Associations => [Language.GrandCompanies, Language.ClanCenturio, Language.ClanCenturio, Language.ClanNutsy, Language.Guildship, Language.DawnHunt];

    #endregion

    #region Answers

    public static string Of(HuntTrainMark mark)
    {
        var expansion = (int)(Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(mark.TerritoryId)?.ExVersion.RowId ?? 0);
        var association = Associations[Math.Min(expansion, Associations.Length - 1)];
        var place = HuntTrainPlaces.Zone(mark);
        return HuntMarks.RankOf(mark.MarkId) switch
        {
            HuntRank.SS => string.Format(Language.SsRankMarkDescription, association),
            HuntRank.Minion => string.Format(Language.MinionMarkDescription, DefaultTagCatalog.CapitalizeFirst(association)),
            HuntRank.S => string.Format(Language.SRankMarkDescription, association, place),
            _ => string.Format(Language.ARankMarkDescription, association, place),
        };
    }

    #endregion
}
