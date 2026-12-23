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

    private static int QueuedRedraws;

    #endregion

    #region Properties

    private static TimeSpan RedrawDelay { get; } = TimeSpan.FromMilliseconds(250);
    private static ConcurrentDictionary<ulong, ShownNameplate> Names { get; } = new();

    #endregion

    #region Start and Stop

    public static void Start()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate += UpdateNameplates;
        Plugin.TerritoryWatcher.TerritoryEntered += ForgetNames;
        ServiceContext.PlayerTrackingService.CurrentPlayerAdded += UpdateMarks;
        ServiceContext.PlayerDataService.PlayerUpdated += UpdateMarks;
    }

    private static void ForgetNames(Territory entered_territory)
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

    public static void Dispose()
    {
        Plugin.NamePlateGuiHandler.OnNamePlateUpdate -= UpdateNameplates;
        Plugin.TerritoryWatcher.TerritoryEntered -= ForgetNames;
        ServiceContext.PlayerTrackingService.CurrentPlayerAdded -= UpdateMarks;
        ServiceContext.PlayerDataService.PlayerUpdated -= UpdateMarks;
    }

    #endregion

    #region Game Events

    private static void UpdateNameplates(INamePlateUpdateContext update_context, IReadOnlyList<INamePlateUpdateHandler> handlers)
    {
        if (Plugin.ClientStateHandler.IsPvP || !ServiceContext.ConfigService.GetConfig().ShowNameplateMarks)
        {
            return;
        }

        var newNames = new List<ulong>();
        foreach (var handler in handlers.Where(h => h.NamePlateKind == NamePlateKind.PlayerCharacter && h.PlayerCharacter != null))
        {
            var seenPlayer = handler.PlayerCharacter!;
            var contentId = seenPlayer.GetContentId();
            if (contentId != 0 && !Names.ContainsKey(contentId))
            {
                Names[contentId] = new ShownNameplate(seenPlayer.Name.TextValue, seenPlayer.HomeWorld.RowId, new PlayerNameplate());
                newNames.Add(contentId);
            }
            else if (Names.TryGetValue(contentId, out var drawnNameplate) && drawnNameplate.Nameplate.NameTextWrap != null)
            {
                handler.NameParts.TextWrap = drawnNameplate.Nameplate.NameTextWrap;
            }
        }

        if (newNames.Count > 0)
        {
            FindMarks(newNames);
        }
    }

    #endregion

    #region Responses

    public static void RefreshNameplates() => FindMarks(Names.Keys.ToList());

    public static void RedrawNameplates() => Plugin.NamePlateGuiHandler.RequestRedraw();

    #endregion

    #region Helpers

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

        var knownPlayer = ServiceContext.PlayerDataService.GetPlayer(content_id, drawnNameplate.Name, drawnNameplate.WorldId);
        var isMarkable = knownPlayer != null && !knownPlayer.IsYourCharacter;
        var nameplate = isMarkable ? PlayerNameplateService.GetPlayerNameplate(knownPlayer!) : new PlayerNameplate();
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
            return previousWrap == null && currentWrap == null;
        }

        return IsSameText(previousWrap.Value.Start, currentWrap.Value.Start) && IsSameText(previousWrap.Value.End, currentWrap.Value.End);
    }

    private static bool IsSameText(SeString first, SeString second)
    {
        return first.Encode()
                    .SequenceEqual(second.Encode());
    }

    private static void QueueRedraw()
    {
        var isAlreadyQueued = Interlocked.Exchange(ref QueuedRedraws, 1) != 0;
        if (!isAlreadyQueued)
        {
            Plugin.GameFramework.RunOnTick(RedrawQueued, RedrawDelay);
        }
    }

    private static void RedrawQueued()
    {
        Interlocked.Exchange(ref QueuedRedraws, 0);
        RedrawNameplates();
    }

    #endregion

    #region Nested Classes

    private record ShownNameplate(string Name, uint WorldId, PlayerNameplate Nameplate);

    #endregion
}
