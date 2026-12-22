using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;

namespace HaveWeMet;

/// <summary>
/// ObjectTable extensions.
/// </summary>
public static class ObjectTableExtension
{
    #region Methods

    /// <summary>
    /// Retrieve all players.
    /// </summary>
    /// <param name="objectTable">Dalamud ObjectTable.</param>
    /// <returns>all players.</returns>
    public static IEnumerable<PlayerData> GetPlayers(this IObjectTable object_table)
    {
        return object_table.Skip(1)
                           .Where(x => x.ObjectKind == ObjectKind.Pc &&
                                       x is IPlayerCharacter)
                           .OfType<IPlayerCharacter>()
                           .Select(p => p.ToPlayerData())
                           .Where(t => t.IsValid())
                           .ToList();
    }

    /// <summary>
    /// Retrieve player by content id.
    /// </summary>
    /// <param name="objectTable">Dalamud ObjectTable.</param>
    /// <param name="contentId">content id.</param>
    /// <returns>player if exists.</returns>
    public static PlayerData? GetPlayerByContentId(this IObjectTable object_table, ulong content_id)
    {
        return object_table.OfType<IPlayerCharacter>()
                           .FirstOrDefault(p => p.GetContentId() == content_id)?.ToPlayerData();
    }

    #endregion
}
