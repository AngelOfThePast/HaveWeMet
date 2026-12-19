using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Game.Gui.NamePlate;

namespace HaveWeMet;

public static class NameplateHandler
{
    #region Fields

    private static readonly ConcurrentDictionary<uint, PlayerNameplate> Nameplates = new();

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate += UpdateNameplates;
        ServiceContext.PlayerProcessService.OnCurrentPlayerAdded += player => UpdateNameplate(player.EntityId, player);
        ServiceContext.PlayerProcessService.OnCurrentPlayerRemoved += player => RemoveNameplate(player.EntityId);
        ServiceContext.PlayerDataService.PlayerUpdated += player => UpdateNameplate(player.EntityId, player);
    }

    public static void UpdateNameplate(uint entity_id, Player player)
    {
        Task.Run(() => SetNameplate(entity_id, player));
    }

    public static void RemoveNameplate(uint entity_id)
    {
        Nameplates.TryRemove(entity_id, out _);
    }

    public static void Dispose()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate -= UpdateNameplates;
    }

    public static void RefreshNameplates()
    {
        Task.Run(() =>
        {
            foreach (var cachedNameplate in Nameplates)
            {
                var player = ServiceContext.PlayerDataService.GetPlayer(cachedNameplate.Key);
                if (player == null)
                {
                    continue;
                }

                SetNameplate(cachedNameplate.Key, player);
            }
        });
    }

    public static void RedrawNameplates()
    {
        Plugin.NamePlateGuiHandler.RequestRedraw();
    }

    private static void SetNameplate(uint entity_id, Player player)
    {
        var nameplate = PlayerNameplateService.GetPlayerNameplate(player);
        Nameplates.AddOrUpdate(entity_id, nameplate, (_, _) => nameplate);
    }

    private static void UpdateNameplates(INamePlateUpdateContext name_plate_update_context, IReadOnlyList<INamePlateUpdateHandler> handlers)
    {
        if (Plugin.ClientStateHandler.IsPvP ||
            !ServiceContext.ConfigService.GetConfig().ShowNameplateMarks)
        {
            return;
        }

        foreach (var handler in handlers)
        {
            if (handler.NamePlateKind != NamePlateKind.PlayerCharacter ||
                handler.PlayerCharacter == null)
            {
                continue;
            }

            if (!Nameplates.TryGetValue(handler.PlayerCharacter.EntityId, out var nameplate))
            {
                continue;
            }

            if (nameplate.NameTextWrap == null)
            {
                continue;
            }

            handler.NameParts.TextWrap = nameplate.NameTextWrap.Value;
        }
    }

    #endregion
}
