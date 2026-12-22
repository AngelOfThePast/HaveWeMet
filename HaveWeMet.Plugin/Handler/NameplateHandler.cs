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
    private static readonly ConcurrentDictionary<ulong, ShownNameplate> Names = new();
    private static int QueuedRedraws;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate += UpdateNameplates;
        Plugin.TerritoryWatcher.OnTerritoryEntered += ForgetNames;
        ServiceContext.PlayerTrackingService.OnCurrentPlayerAdded += UpdateMarks;
        ServiceContext.PlayerDataService.PlayerUpdated += UpdateMarks;
    }

    public static void Dispose()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate -= UpdateNameplates;
        Plugin.TerritoryWatcher.OnTerritoryEntered -= ForgetNames;
        ServiceContext.PlayerTrackingService.OnCurrentPlayerAdded -= UpdateMarks;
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

    private static void ForgetNames(Territory exited_territory)
    {
        Names.Clear();
        QueueRedraw();
    }

    private static void UpdateMarks(Player changed_player)
    {
        if (Names.ContainsKey(changed_player.ContentId))
        {
            FindMarks([changed_player.ContentId]);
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
        if (!Names.TryGetValue(content_id, out var drawnNameplate))
        {
            return;
        }

        var nameplate = new PlayerNameplate();
        var knownPlayer = ServiceContext.PlayerDataService.GetPlayer(content_id, drawnNameplate.Name, drawnNameplate.WorldId);
        if (knownPlayer != null && !knownPlayer.IsYourCharacter)
        {
            nameplate = PlayerNameplateService.GetPlayerNameplate(knownPlayer);
        }

        if (!Names.ContainsKey(content_id))
        {
            return;
        }

        Names[content_id] = drawnNameplate with { Nameplate = nameplate };
        if (!HasSameMarks(drawnNameplate.Nameplate, nameplate))
        {
            QueueRedraw();
        }
    }

    private static bool HasSameMarks(PlayerNameplate previous, PlayerNameplate current)
    {
        var previousWrap = previous.NameTextWrap;
        var currentWrap = current.NameTextWrap;
        if (previousWrap == null || currentWrap == null)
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
        if (Plugin.ClientStateHandler.IsPvP || !ServiceContext.ConfigService.GetConfig().ShowNameplateMarks)
        {
            return;
        }

        var newNames = new List<ulong>();
        foreach (var handler in handlers)
        {
            if (handler.NamePlateKind != NamePlateKind.PlayerCharacter || handler.PlayerCharacter == null)
            {
                continue;
            }

            var contentId = handler.PlayerCharacter.GetContentId();
            if (contentId == 0)
            {
                continue;
            }

            if (!Names.TryGetValue(contentId, out var drawnNameplate))
            {
                Names[contentId] = new ShownNameplate(handler.PlayerCharacter.Name.TextValue, handler.PlayerCharacter.HomeWorld.RowId, new PlayerNameplate());
                newNames.Add(contentId);
                continue;
            }

            if (drawnNameplate.Nameplate.NameTextWrap == null)
            {
                continue;
            }

            handler.NameParts.TextWrap = drawnNameplate.Nameplate.NameTextWrap.Value;
        }

        if (newNames.Count > 0)
        {
            FindMarks(newNames);
        }
    }

    #endregion

    #region Nested Classes

    private record ShownNameplate(string Name, uint WorldId, PlayerNameplate Nameplate);

    #endregion
}
