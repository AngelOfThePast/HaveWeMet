using System.Collections.Generic;

namespace HaveWeMet;

public interface IPlayerCache
{
    void Initialize(IComparer<Player> comparer);
    void Add(Player player_to_add);
    void Remove(Player player_to_remove);
    void Resort(IComparer<Player> comparer);
    Player? Get(int player_id);
}