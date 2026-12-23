using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;

namespace HaveWeMet;

public class SoupWatcher
{
    #region Fields

    private const uint RaidenNameId = 7973;
    private const uint AbsoluteVirtueNameId = 7976;
    private const uint SupportFateId = 1422;
    private const long SupportEntryWindowMilliseconds = 1800000;

    #endregion

    #region Properties

    private bool SawRaidenAlive { get; set; }
    private bool SawVirtueAlive { get; set; }
    private bool IsRaidenDead { get; set; }
    private bool IsVirtueDead { get; set; }
    private HashSet<int> SupportPlayerIds { get; } = [];
    private int EncounterId { get; set; }

    private bool IsBetweenRaidenAndVirtueDeaths => this.IsRaidenDead && !this.IsVirtueDead;

    #endregion

    #region Start and Stop

    public void Start(Encounter started_encounter, bool was_resumed)
    {
        this.EncounterId = started_encounter.Id;
        this.SawRaidenAlive = false;
        this.SawVirtueAlive = false;
        this.IsRaidenDead = was_resumed;
        this.IsVirtueDead = false;

        var supportFate = FieldOpEvents.ForEncounter(started_encounter.Id).LastOrDefault(IsRecentSupportFate);
        this.SupportPlayerIds.Clear();
        if (supportFate != null)
        {
            this.SupportPlayerIds.UnionWith(FieldOpEvents.Players(supportFate.Id).Select(p => p.PlayerId));
            PlayerEncounterService.MarkYourselfSoup(started_encounter, supportFate.YourJobIds.LastOrDefault());
        }
    }

    private static bool IsRecentSupportFate(EncounterEvent encounter_event)
    {
        var isSupportFate = encounter_event.Type == EncounterEventType.NotoriousMonster && encounter_event.GameId == SupportFateId;
        return isSupportFate && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - encounter_event.Ended <= SupportEntryWindowMilliseconds;
    }

    #endregion

    #region Game Events

    public void Watch(IReadOnlyCollection<IBattleNpc> npcs)
    {
        var raiden = npcs.FirstOrDefault(n => n.NameId == RaidenNameId);
        var virtue = npcs.FirstOrDefault(n => n.NameId == AbsoluteVirtueNameId);
        this.SawRaidenAlive |= IsAlive(raiden);
        this.SawVirtueAlive |= IsAlive(virtue);
        var isRaidenGone = this.SawRaidenAlive && (raiden != null || IsAlive(virtue));
        this.IsRaidenDead = !IsAlive(raiden) && (this.IsRaidenDead || isRaidenGone);
        this.IsVirtueDead |= this.SawVirtueAlive && virtue?.CurrentHp == 0;
    }

    private static bool IsAlive(IBattleNpc? npc) => npc?.CurrentHp > 0;

    #endregion

    #region Responses

    public void MarkLateArrivals(IEnumerable<Player> new_players)
    {
        foreach (var newPlayer in new_players.Where(p => this.IsBetweenRaidenAndVirtueDeaths || this.SupportPlayerIds.Contains(p.Id)))
        {
            PlayerEncounterService.MarkSoup(this.EncounterId, newPlayer.Id);
        }
    }

    #endregion
}
