using System;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;

namespace HaveWeMet;

public static class PullTracker
{
    #region Fields

    private const int TenthsPerWhole = 1000;
    private const byte EnemySubKind = 5;

    #endregion

    #region Properties

    private static long PullStartedAt { get; set; }
    private static long LastInCombatAt { get; set; }
    private static uint BossNameId { get; set; }
    private static int BossHpTenths { get; set; }

    #endregion

    #region Game Events

    public static void Watch()
    {
        if (!IsHighEndDuty())
        {
            Forget();
            return;
        }

        if (!Plugin.ConditionHandler[ConditionFlag.InCombat])
        {
            return;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        PullStartedAt = PullStartedAt == 0 ? now : PullStartedAt;
        LastInCombatAt = now;
        var boss = Plugin.ObjectTable.OfType<IBattleNpc>()
                                     .Where(n => n.SubKind == EnemySubKind && n.IsTargetable && n.MaxHp > 0 && n.CurrentHp > 0)
                                     .MaxBy(n => n.MaxHp);
        if (boss != null)
        {
            BossNameId = boss.NameId;
            BossHpTenths = (int)Math.Ceiling((double)boss.CurrentHp * TenthsPerWhole / boss.MaxHp);
        }
    }

    private static bool IsHighEndDuty()
    {
        return Sheets.TerritoryLookup.TryGetValue((uint)Plugin.ClientStateHandler.TerritoryType, out var currentTerritory) &&
               currentTerritory.LocationType == LocationType.HighEndContent;
    }

    #endregion

    #region Responses

    public static void EndPull(bool was_cleared)
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (PullStartedAt != 0 && LastInCombatAt > PullStartedAt && currentEncounter != null)
        {
            var pull = new LongestPull((currentEncounter.Wipes ?? 0) + 1, LastInCombatAt - PullStartedAt, BossNameId, was_cleared ? 0 : BossHpTenths);
            Plugin.PluginLog.Information($"[Pulls] Pull {pull.Number} {(was_cleared ? "cleared" : "wiped")} after {TimeSpan.FromMilliseconds(pull.Milliseconds):m\\:ss} on boss {pull.BossNameId} at {pull.HpTenths / 10f:0.0}%.");
            RepositoryContext.EncounterRepository.KeepLongestPull(currentEncounter.Id, pull);
        }

        Forget();
    }

    #endregion

    #region Helpers

    private static void Forget()
    {
        PullStartedAt = 0;
        LastInCombatAt = 0;
        BossNameId = 0;
        BossHpTenths = 0;
    }

    #endregion
}
