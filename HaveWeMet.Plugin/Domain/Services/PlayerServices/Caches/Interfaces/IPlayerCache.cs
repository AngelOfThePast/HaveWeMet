using System.Collections.Generic;

namespace HaveWeMet;

public interface IPlayerCache
{
    void Initialize(IComparer<Player> comparer);
    void Add(Player playerToAdd);
    void Remove(Player playerToRemove);
    void Resort(IComparer<Player> comparer);
    Player? Get(int playerId);
}