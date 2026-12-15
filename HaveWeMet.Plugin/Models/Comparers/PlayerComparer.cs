using System;
using System.Collections.Generic;

namespace HaveWeMet.Models.Comparers;

public class PlayerComparer : IComparer<Player>
{
    public readonly Dictionary<int, int> CategoryRanks;
    public readonly int DefaultRank;
    private readonly PlayerSortOrder SortOrder;

    public PlayerComparer(Dictionary<int, int> categoryRanks, int defaultRank, PlayerSortOrder sortOrder)
    {
        SortOrder = sortOrder;
        CategoryRanks = categoryRanks;
        CategoryRanks.Add(0, defaultRank);
        DefaultRank = defaultRank;
    }

    public int Compare(Player? x, Player? y)
    {
        try
        {
            if (ReferenceEquals(x, y))
                return 0;

            if (ReferenceEquals(null, y))
                return 1;

            if (ReferenceEquals(null, x))
                return -1;

            var xRank = CategoryRanks.GetValueOrDefault(x.PrimaryCategoryId, DefaultRank);
            var yRank = CategoryRanks.GetValueOrDefault(y.PrimaryCategoryId, DefaultRank);

            var categoryComparison = xRank.CompareTo(yRank);
            if (categoryComparison != 0)
                return categoryComparison;

            var orderComparison = CompareBySortOrder(x, y);
            if (orderComparison != 0)
                return orderComparison;

            var nameComparison = string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
            if (nameComparison != 0)
                return nameComparison;

            var worldComparison = x.WorldId.CompareTo(y.WorldId);

            // ReSharper disable once ConvertIfStatementToReturnStatement
            if (worldComparison != 0)
                return worldComparison;

            return x.Created.CompareTo(y.Created);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private int CompareBySortOrder(Player x, Player y) => SortOrder switch
    {
        PlayerSortOrder.Recent => y.LastSeen.CompareTo(x.LastSeen),
        PlayerSortOrder.MostSeen => y.SeenCount.CompareTo(x.SeenCount),
        _ => 0,
    };
}
