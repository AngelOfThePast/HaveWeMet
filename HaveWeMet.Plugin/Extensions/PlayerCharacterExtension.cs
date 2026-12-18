using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace HaveWeMet;

/// <summary>
/// PlayerCharacter extensions.
/// </summary>
public static class PlayerCharacterExtension
{
    #region Methods

    /// <summary>
    /// Convert IPlayerCharacter to PlayerData.
    /// </summary>
    /// <param name="character">IPlayerCharacter.</param>
    /// <returns>PlayerData.</returns>
    public static PlayerData ToPlayerData(this IPlayerCharacter character)
    {
        return new()
        {
            GameObjectId = character.GameObjectId,
            EntityId = character.EntityId,
            ContentId = character.GetContentId(),
            Name = character.Name.TextValue,
            HomeWorld = character.HomeWorld.RowId,
            ClassJob = character.ClassJob.RowId,
            Level = character.Level,
            Customize = character.Customize.ToArray(),
            CompanyTag = character.CompanyTag.TextValue,
            IsLocalPlayer = false,
            IsDead = character.IsDead,
            Position = character.Position,
            StatusIds = character.GetStatusIds(),
        };
    }

    /// <summary>
    /// Get active status ids. Characters in cutscenes can have no status list at all.
    /// </summary>
    /// <param name="character">IPlayerCharacter.</param>
    /// <returns>status ids.</returns>
    public static uint[] GetStatusIds(this IPlayerCharacter character)
    {
        var statuses = character.StatusList;
        return statuses.Address == 0 ? [] : statuses.Select(s => s.StatusId)
                                                    .Where(s => s != 0)
                                                    .ToArray();
    }

    /// <summary>
    /// Get content id.
    /// </summary>
    /// <param name="character">IPlayerCharacter.</param>
    /// <returns>content id.</returns>
    public static unsafe ulong GetContentId(this IPlayerCharacter character)
    {
        return ((Character*)character.Address)->ContentId;
    }

    #endregion
}
