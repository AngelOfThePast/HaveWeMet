using Dalamud.Plugin.Services;

namespace HaveWeMet;

public static class ClientStateExtensions
{
    #region Methods

    public static LocalPlayerData? GetLocalPlayer(this IClientState client_state)
    {
        if (!Plugin.PlayerState.IsLoaded || Plugin.ObjectTable.LocalPlayer == null)
        {
            return null;
        }

        var localPlayer = new LocalPlayerData
        {
            Name = Plugin.PlayerState.CharacterName,
            HomeWorld = Plugin.PlayerState.HomeWorld.RowId,
            ContentId = Plugin.PlayerState.ContentId,
            Customize = Plugin.ObjectTable.LocalPlayer.Customize.ToArray(),
        };

        return localPlayer.IsValid() ? localPlayer : null;
    }

    #endregion
}
