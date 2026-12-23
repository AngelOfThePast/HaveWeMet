using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Objects.Types;

namespace HaveWeMet;

public static class TreasureDungeonTracker
{
    #region Fields

    private const uint SummonAppearsMessage = 9353;
    private const uint SummonReplacedMessage = 9352;
    private const uint SummonGoneMessage = 9360;
    private const uint SlotSummonAppearsMessage = 11269;
    private const uint SlotSummonBeatenMessage = 11270;
    private const uint GateOpensMessage = 6998;
    private const uint LaterGateOpensMessage = 9365;
    private const uint TrappedMessage = 6999;
    private const int FirstChamber = 1;

    #endregion

    #region Properties

    private static uint[] RareGuestNameIds { get; } = [8682, 8683, 9773, 9774];
    private static Dictionary<ulong, int> GuestsHere { get; } = [];
    private static HashSet<ulong> GuestsBeaten { get; } = [];

    #endregion

    #region Start and Stop

    public static void Start() => Plugin.ChatGuiHandler.LogMessage += OnLogMessage;

    public static void Dispose() => Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;

    #endregion

    #region Game Events

    public static void WatchRareGuests()
    {
        if (!TryGetRun(out var encounterId))
        {
            GuestsHere.Clear();
            GuestsBeaten.Clear();
            return;
        }

        var rareGuests = Plugin.ObjectTable.OfType<IBattleNpc>()
                                           .Where(n => RareGuestNameIds.Contains(n.NameId));
        foreach (var guest in rareGuests)
        {
            if (!GuestsHere.TryGetValue(guest.GameObjectId, out var summonId))
            {
                summonId = AddSummon(encounterId, guest.NameId, TreasureSummonKind.RareGuest);
                GuestsHere[guest.GameObjectId] = summonId;
            }

            if (guest.IsDead && GuestsBeaten.Add(guest.GameObjectId))
            {
                RepositoryContext.TreasureDungeonRepository.MarkBeaten(summonId);
            }
        }
    }

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => FollowRun(message), "follow a treasure dungeon run");
    }

    private static void FollowRun(ILogMessage message)
    {
        if (!TryGetRun(out var encounterId))
        {
            return;
        }

        message.TryGetIntParameter(0, out var firstNumber);
        message.TryGetIntParameter(1, out var secondNumber);
        switch (message.LogMessageId)
        {
            case SummonAppearsMessage:
            case SummonReplacedMessage:
                AddSummon(encounterId, (uint)secondNumber, (TreasureSummonKind)firstNumber);
                break;
            case SlotSummonAppearsMessage:
                // The slot machine's kinds start at Lesser, one below the other dungeons' numbers.
                AddSummon(encounterId, (uint)secondNumber, (TreasureSummonKind)(firstNumber + 1));
                break;
            case SummonGoneMessage when firstNumber == 0:
            case SlotSummonBeatenMessage:
                RepositoryContext.TreasureDungeonRepository.MarkLatestBeaten(encounterId);
                break;
            case GateOpensMessage:
            case LaterGateOpensMessage:
                RepositoryContext.TreasureDungeonRepository.ReachChamber(encounterId, firstNumber + 1);
                break;
            case TrappedMessage:
                RepositoryContext.TreasureDungeonRepository.ReachChamber(encounterId, FirstChamber);
                break;
        }
    }

    private static int AddSummon(int encounter_id, uint name_id, TreasureSummonKind kind)
    {
        return RepositoryContext.TreasureDungeonRepository.AddSummon(encounter_id, new TreasureSummon(name_id, kind, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), false));
    }

    private static bool TryGetRun(out int encounter_id)
    {
        encounter_id = 0;
        if (DutyCategories.Of(Plugin.ClientStateHandler.TerritoryType) == DutyCategory.TreasureDungeon)
        {
            encounter_id = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;
        }

        return encounter_id != 0;
    }

    #endregion
}
