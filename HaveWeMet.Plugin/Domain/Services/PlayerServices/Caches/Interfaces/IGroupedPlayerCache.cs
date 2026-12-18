using System;
using System.Collections.Generic;

namespace HaveWeMet;

public interface IGroupedPlayerCache: IPlayerCache
{
    Player? FindFirst(int group_id, Func<Player, bool> filter);
    List<Player> Get(int group_id, int start, int count);
    List<Player> Get(int group_id, Func<Player, bool> filter, int start, int count);
    List<Player> GetAll(int group_id);
    Dictionary<int, Player>? GetGroup(int group_id);
    void AddGroup(int group_id);
    void RemoveGroup(int group_id);
    int Count(int group_id);
    int Count(int group_id, Func<Player, bool> filter);
}