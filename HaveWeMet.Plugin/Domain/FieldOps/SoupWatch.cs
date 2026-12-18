using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class SoupWatch
{
    #region Fields

    private const uint RaidenNameId = 7973;
    private const uint AbsoluteVirtueNameId = 7976;
    private const uint SupportFateId = 1422;
    private const long SupportEntryWindowMilliseconds = 1800000;
    private bool SawRaidenAlive;
    private bool SawVirtueAlive;
    private bool IsRaidenDead;
    private bool IsVirtueDead;
    private HashSet<int> SupportPlayerIds = [];
    private int EncounterId;

    #endregion

    #region Properties

    private bool IsBetweenRaidenAndVirtueDeaths => IsRaidenDead && !IsVirtueDead;

    #endregion

    #region Methods

    public void Start(Encounter encounter, bool wasResumed)
    {
        EncounterId = encounter.Id;
        SawRaidenAlive = false;
        SawVirtueAlive = false;
        IsRaidenDead = wasResumed;
        IsVirtueDead = false;
        JoinWithSupportGroup(encounter);
    }

    public void Watch(IReadOnlyCollection<IBattleNpc> npcs)
    {
        var raiden = npcs.FirstOrDefault(npc => npc.NameId == RaidenNameId);
        var virtue = npcs.FirstOrDefault(npc => npc.NameId == AbsoluteVirtueNameId);
        SawRaidenAlive |= IsAlive(raiden);
        SawVirtueAlive |= IsAlive(virtue);
        IsRaidenDead = !IsAlive(raiden) && (IsRaidenDead || (SawRaidenAlive && (raiden != null || IsAlive(virtue))));
        IsVirtueDead |= SawVirtueAlive && virtue is { CurrentHp: 0 };
    }

    public void MarkLateArrivals(IEnumerable<Player> newPlayers)
    {
        foreach (var player in newPlayers.Where(player => IsBetweenRaidenAndVirtueDeaths || SupportPlayerIds.Contains(player.Id)))
        {
            PlayerEncounterService.MarkSoup(EncounterId, player.Id);
        }
    }

    private void JoinWithSupportGroup(Encounter encounter)
    {
        var supportFate = FieldOpEvents.ForEncounter(encounter.Id).LastOrDefault(IsRecentSupportFate);
        SupportPlayerIds = supportFate == null ? [] : FieldOpEvents.Players(supportFate.Id).Select(player => player.PlayerId).ToHashSet();
        if (supportFate != null)
        {
            PlayerEncounterService.MarkYourselfSoup(encounter, supportFate.YourJobIds.LastOrDefault());
        }
    }

    private static bool IsRecentSupportFate(EncounterEvent encounterEvent) =>
        encounterEvent is { Type: EncounterEventType.NotoriousMonster, GameId: SupportFateId }
        && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - encounterEvent.Ended <= SupportEntryWindowMilliseconds;

    private static bool IsAlive(IBattleNpc? npc) => npc is { CurrentHp: > 0 };

    #endregion
}
