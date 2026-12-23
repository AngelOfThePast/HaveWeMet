using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class RouletteQueue
{
    #region Fields

    private const long EntryWindowMilliseconds = 60000;
    private static volatile QueuedRoulette? Queued;

    #endregion

    #region Properties

    private static long LastQueuedAt { get; set; }

    #endregion

    #region Game Events

    public static unsafe void Watch()
    {
        var finder = ContentsFinder.Instance();
        if (finder == null || finder->QueueInfo.QueueState == ContentsFinderQueueState.None)
        {
            return;
        }

        LastQueuedAt = Environment.TickCount64;
        var queueState = finder->QueueInfo.QueueState;
        var rouletteId = RouletteIdOf(ref finder->QueueInfo);
        if (Roulettes.IsTracked(rouletteId))
        {
            Remember(rouletteId, queueState);
        }
        else if (queueState <= ContentsFinderQueueState.Queued)
        {
            Queued = null;
        }
    }

    private static void Remember(uint roulette_id, ContentsFinderQueueState queue_state)
    {
        var lastQueued = Queued;
        var partyIds = IsWaiting(queue_state, lastQueued == null) ? PartyRoster.ReadCurrentContentIds() : lastQueued?.PartyContentIds ?? [];
        if (lastQueued?.RouletteId != roulette_id || !lastQueued.PartyContentIds.SetEquals(partyIds))
        {
            Queued = new QueuedRoulette(roulette_id, partyIds);
            Plugin.PluginLog.Information($"[Roulette] {queue_state} for roulette {roulette_id} with a party of {Math.Max(partyIds.Count, 1)}.");
        }
    }

    private static bool IsWaiting(ContentsFinderQueueState state, bool was_just_loaded)
    {
        // HWM can load after the queue pops, and until the duty starts the party is still the one that queued.
        var isInQueue = was_just_loaded || state == ContentsFinderQueueState.Pending || state == ContentsFinderQueueState.Queued || state == ContentsFinderQueueState.Ready;
        return isInQueue && !Plugin.ConditionHandler.Any(ConditionFlag.BoundByDuty, ConditionFlag.BoundByDuty56, ConditionFlag.BoundByDuty95, ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51);
    }

    private static uint RouletteIdOf(ref ContentsFinderQueueInfo queue)
    {
        var hasPopped = queue.PoppedQueueEntry.ContentType == ContentsType.Roulette && queue.QueueState >= ContentsFinderQueueState.Ready;
        return hasPopped ? queue.PoppedQueueEntry.Id : queue.QueuedContentRouletteId;
    }

    #endregion

    #region Responses

    public static QueuedRoulette? ReadForDuty()
    {
        return Environment.TickCount64 - LastQueuedAt <= EntryWindowMilliseconds ? Queued : null;
    }

    #endregion
}

public sealed record QueuedRoulette(uint RouletteId, HashSet<ulong> PartyContentIds);
