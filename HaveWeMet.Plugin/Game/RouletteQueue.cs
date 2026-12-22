using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public sealed record QueuedRoulette(uint RouletteId, HashSet<ulong> PartyContentIds);

public static class RouletteQueue
{
    #region Fields

    private const long EntryWindowMilliseconds = 60000;
    private static volatile QueuedRoulette? Queued;
    private static long LastQueuedAt;

    #endregion

    #region Methods

    public static QueuedRoulette? ReadForDuty()
    {
        return Environment.TickCount64 - LastQueuedAt <= EntryWindowMilliseconds ? Queued : null;
    }

    public static unsafe void Watch()
    {
        var finder = ContentsFinder.Instance();
        if (finder == null || finder->QueueInfo.QueueState == ContentsFinderQueueState.None)
        {
            return;
        }

        LastQueuedAt = Environment.TickCount64;
        var rouletteId = RouletteIdOf(ref finder->QueueInfo);
        if (!Roulettes.IsTracked(rouletteId))
        {
            if (finder->QueueInfo.QueueState <= ContentsFinderQueueState.Queued)
            {
                Queued = null;
            }

            return;
        }

        var partyIds = IsWaiting(finder->QueueInfo.QueueState, Queued == null) ? PartyRoster.ReadCurrentContentIds() : Queued?.PartyContentIds ?? [];
        if (Queued is { } queued &&
            queued.RouletteId == rouletteId &&
            queued.PartyContentIds.SetEquals(partyIds))
        {
            return;
        }

        Queued = new QueuedRoulette(rouletteId, partyIds);
        Plugin.PluginLog.Information($"[Roulette] {finder->QueueInfo.QueueState} for roulette {rouletteId} with a party of {Math.Max(partyIds.Count, 1)}.");
    }

    private static uint RouletteIdOf(ref ContentsFinderQueueInfo queue)
    {
        return queue.PoppedQueueEntry.ContentType == ContentsType.Roulette &&
               queue.QueueState >= ContentsFinderQueueState.Ready
            ? queue.PoppedQueueEntry.Id
            : queue.QueuedContentRouletteId;
    }

    private static bool IsWaiting(ContentsFinderQueueState state, bool was_just_loaded)
    {
        // HWM can load after the queue pops, and until the duty starts the party is still the one that queued.
        return (was_just_loaded ||
                state is ContentsFinderQueueState.Pending or ContentsFinderQueueState.Queued or ContentsFinderQueueState.Ready) &&
               !Plugin.ConditionHandler.Any(ConditionFlag.BoundByDuty, ConditionFlag.BoundByDuty56, ConditionFlag.BoundByDuty95, ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51);
    }

    #endregion
}
