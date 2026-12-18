using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;

namespace HaveWeMet;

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

    private bool IsBetweenRaidenAndVirtueDeaths => this.IsRaidenDead &&
                                                   !this.IsVirtueDead;

    #endregion

    #region Methods

    public void Start(Encounter encounter, bool was_resumed)
    {
        this.EncounterId = encounter.Id;
        this.SawRaidenAlive = false;
        this.SawVirtueAlive = false;
        this.IsRaidenDead = was_resumed;
        this.IsVirtueDead = false;
        this.JoinWithSupportGroup(encounter);
    }

    public void Watch(IReadOnlyCollection<IBattleNpc> npcs)
    {
        var raiden = npcs.FirstOrDefault(n => n.NameId == RaidenNameId);
        var virtue = npcs.FirstOrDefault(n => n.NameId == AbsoluteVirtueNameId);
        this.SawRaidenAlive |= IsAlive(raiden);
        this.SawVirtueAlive |= IsAlive(virtue);
        this.IsRaidenDead = !IsAlive(raiden) &&
                            (this.IsRaidenDead ||
                             (this.SawRaidenAlive &&
                              (raiden != null ||
                               IsAlive(virtue))));
        this.IsVirtueDead |= this.SawVirtueAlive &&
                             virtue is { CurrentHp: 0 };
    }

    public void MarkLateArrivals(IEnumerable<Player> new_players)
    {
        foreach (var player in new_players.Where(p => this.IsBetweenRaidenAndVirtueDeaths ||
                                                      this.SupportPlayerIds.Contains(p.Id)))
        {
            PlayerEncounterService.MarkSoup(this.EncounterId, player.Id);
        }
    }

    private void JoinWithSupportGroup(Encounter encounter)
    {
        var supportFate = FieldOpEvents.ForEncounter(encounter.Id).LastOrDefault(IsRecentSupportFate);
        this.SupportPlayerIds = supportFate == null ? [] : FieldOpEvents.Players(supportFate.Id).Select(p => p.PlayerId)
                                                                                                .ToHashSet();
        if (supportFate != null)
        {
            PlayerEncounterService.MarkYourselfSoup(encounter, supportFate.YourJobIds.LastOrDefault());
        }
    }

    private static bool IsRecentSupportFate(EncounterEvent encounter_event)
    {
        return encounter_event is { Type: EncounterEventType.NotoriousMonster, GameId: SupportFateId } &&
               DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - encounter_event.Ended <= SupportEntryWindowMilliseconds;
    }

    private static bool IsAlive(IBattleNpc? npc)
    {
        return npc is { CurrentHp: > 0 };
    }

    #endregion
}
