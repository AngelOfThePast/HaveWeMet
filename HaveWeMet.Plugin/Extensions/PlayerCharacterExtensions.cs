using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace HaveWeMet;

public static class PlayerCharacterExtensions
{
    #region Methods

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

    // Characters in cutscenes can have no status list at all.
    public static uint[] GetStatusIds(this IPlayerCharacter character)
    {
        var statuses = character.StatusList;
        return statuses.Address == 0 ? [] : statuses.Select(s => s.StatusId)
                                                    .Where(s => s != 0)
                                                    .ToArray();
    }

    public static unsafe ulong GetContentId(this IPlayerCharacter character)
    {
        return ((Character*)character.Address)->ContentId;
    }

    #endregion
}
