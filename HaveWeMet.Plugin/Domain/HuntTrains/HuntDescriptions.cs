using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class HuntDescriptions
{
    #region Fields

    private static readonly string[] Associations = ["the Grand Companies", "Clan Centurio", "Clan Centurio", "Clan Nutsy", "the Guildship", "the Dawn Hunt"];

    #endregion

    #region Methods

    public static string Of(HuntTrainMark mark)
    {
        var association = AssociationOf(mark.TerritoryId);
        var place = HuntTrainPlaces.Zone(mark);
        return HuntMarks.RankOf(mark.MarkId) switch
        {
            HuntRank.SS => $"A Mark {association} believed to be a myth. It must have been drawn out by the death of an Extremely Dangerous Mark.",
            HuntRank.Minion => $"{char.ToUpperInvariant(association[0])}{association[1..]} reports that these are the harbingers of a mythological mark.",
            HuntRank.S => $"An Extremely Dangerous Mark known by {association} to be located in {place}.",
            _ => $"A Dangerous Mark known by {association} to be located in {place}.",
        };
    }

    private static string AssociationOf(uint territoryId)
    {
        var expansion = (int)(Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.ExVersion.RowId ?? 0);
        return Associations[System.Math.Min(expansion, Associations.Length - 1)];
    }

    #endregion
}
