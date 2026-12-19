using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Gui.NamePlate;
using Dalamud.Game.Text.SeStringHandling;

namespace HaveWeMet;

public static class NameplateHandler
{
    #region Fields

    private static readonly TimeSpan RedrawDelay = TimeSpan.FromMilliseconds(250);
    private static readonly ConcurrentDictionary<ulong, SeenName> Names = new();
    private static int QueuedRedraws;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate += UpdateNameplates;
        Plugin.PlayerLocationManager.OnLocationStarted += ForgetNames;
        ServiceContext.PlayerProcessService.OnCurrentPlayerAdded += UpdateMarks;
        ServiceContext.PlayerDataService.PlayerUpdated += UpdateMarks;
    }

    public static void Dispose()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate -= UpdateNameplates;
        Plugin.PlayerLocationManager.OnLocationStarted -= ForgetNames;
        ServiceContext.PlayerProcessService.OnCurrentPlayerAdded -= UpdateMarks;
        ServiceContext.PlayerDataService.PlayerUpdated -= UpdateMarks;
    }

    public static void RefreshNameplates()
    {
        FindMarks(Names.Keys.ToList());
    }

    public static void RedrawNameplates()
    {
        Plugin.NamePlateGuiHandler.RequestRedraw();
    }

    private static void ForgetNames(LocationData location)
    {
        Names.Clear();
        QueueRedraw();
    }

    private static void UpdateMarks(Player player)
    {
        if (Names.ContainsKey(player.ContentId))
        {
            FindMarks([player.ContentId]);
        }
    }

    private static void FindMarks(List<ulong> content_ids)
    {
        Task.Run(() =>
        {
            foreach (var contentId in content_ids)
            {
                SafeAction.Run(() => FindMarks(contentId), "Failed to find a player's nameplate marks.");
            }
        });
    }

    private static void FindMarks(ulong content_id)
    {
        if (!Names.TryGetValue(content_id, out var seenName))
        {
            return;
        }

        var nameplate = new PlayerNameplate();
        var player = ServiceContext.PlayerDataService.GetPlayer(content_id, seenName.Name, seenName.WorldId);
        if (player != null &&
            !player.IsYourCharacter)
        {
            nameplate = PlayerNameplateService.GetPlayerNameplate(player);
        }

        if (!Names.ContainsKey(content_id))
        {
            return;
        }

        Names[content_id] = seenName with { Nameplate = nameplate };
        if (!HasSameMarks(seenName.Nameplate, nameplate))
        {
            QueueRedraw();
        }
    }

    private static bool HasSameMarks(PlayerNameplate previous, PlayerNameplate current)
    {
        var previousWrap = previous.NameTextWrap;
        var currentWrap = current.NameTextWrap;
        if (previousWrap == null ||
            currentWrap == null)
        {
            return previousWrap == null &&
                   currentWrap == null;
        }

        return IsSameText(previousWrap.Value.Start, currentWrap.Value.Start) &&
               IsSameText(previousWrap.Value.End, currentWrap.Value.End);
    }

    private static bool IsSameText(SeString first, SeString second)
    {
        return first.Encode()
                    .SequenceEqual(second.Encode());
    }

    private static void QueueRedraw()
    {
        if (Interlocked.Exchange(ref QueuedRedraws, 1) != 0)
        {
            return;
        }

        Plugin.GameFramework.RunOnTick(() =>
        {
            Interlocked.Exchange(ref QueuedRedraws, 0);
            RedrawNameplates();
        }, RedrawDelay);
    }

    private static void UpdateNameplates(INamePlateUpdateContext name_plate_update_context, IReadOnlyList<INamePlateUpdateHandler> handlers)
    {
        if (Plugin.ClientStateHandler.IsPvP ||
            !ServiceContext.ConfigService.GetConfig().ShowNameplateMarks)
        {
            return;
        }

        var newNames = new List<ulong>();
        foreach (var handler in handlers)
        {
            if (handler.NamePlateKind != NamePlateKind.PlayerCharacter ||
                handler.PlayerCharacter == null)
            {
                continue;
            }

            var contentId = handler.PlayerCharacter.GetContentId();
            if (contentId == 0)
            {
                continue;
            }

            if (!Names.TryGetValue(contentId, out var seenName))
            {
                Names[contentId] = new SeenName(handler.PlayerCharacter.Name.TextValue, handler.PlayerCharacter.HomeWorld.RowId, new PlayerNameplate());
                newNames.Add(contentId);
                continue;
            }

            if (seenName.Nameplate.NameTextWrap == null)
            {
                continue;
            }

            handler.NameParts.TextWrap = seenName.Nameplate.NameTextWrap.Value;
        }

        if (newNames.Count > 0)
        {
            FindMarks(newNames);
        }
    }

    #endregion

    #region Nested Classes

    private record SeenName(string Name, uint WorldId, PlayerNameplate Nameplate);

    #endregion
}
