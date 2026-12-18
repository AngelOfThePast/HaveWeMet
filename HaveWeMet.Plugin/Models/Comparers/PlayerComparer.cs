using System;
using System.Collections.Generic;
using HaveWeMet.Domain;

namespace HaveWeMet.Models.Comparers;

public class PlayerComparer(PlayerSortOrder sortOrder) : IComparer<Player>
{
    #region Methods

    public int Compare(Player? x, Player? y)
    {
        try
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (ReferenceEquals(null, y))
            {
                return 1;
            }

            if (ReferenceEquals(null, x))
            {
                return -1;
            }

            var orderComparison = CompareBySortOrder(x, y);
            if (orderComparison != 0)
            {
                return orderComparison;
            }

            var nameComparison = string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
            if (nameComparison != 0)
            {
                return nameComparison;
            }

            var worldComparison = x.WorldId.CompareTo(y.WorldId);

            // ReSharper disable once ConvertIfStatementToReturnStatement
            if (worldComparison != 0)
            {
                return worldComparison;
            }

            return x.Created.CompareTo(y.Created);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private int CompareBySortOrder(Player x, Player y) => sortOrder switch
    {
        PlayerSortOrder.Recent => y.LastSeen.CompareTo(x.LastSeen),
        PlayerSortOrder.MostSeen => TimesSeen.Meetings(y).CompareTo(TimesSeen.Meetings(x)),
        _ => 0,
    };

    #endregion
}
