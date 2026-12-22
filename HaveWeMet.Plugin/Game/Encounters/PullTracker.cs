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
    private static long PullStartedAt;
    private static long LastInCombatAt;
    private static uint BossNameId;
    private static int BossHpTenths;

    #endregion

    #region Methods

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
        if (PullStartedAt == 0)
        {
            PullStartedAt = now;
        }

        LastInCombatAt = now;

        var boss = Plugin.ObjectTable.OfType<IBattleNpc>()
                                     .Where(n => n.SubKind == EnemySubKind &&
                                                 n.IsTargetable &&
                                                 n.MaxHp > 0 &&
                                                 n.CurrentHp > 0)
                                     .MaxBy(n => n.MaxHp);
        if (boss == null)
        {
            return;
        }

        BossNameId = boss.NameId;
        BossHpTenths = (int)Math.Ceiling((double)boss.CurrentHp * TenthsPerWhole / boss.MaxHp);
    }

    public static void EndPull(bool was_cleared)
    {
        if (PullStartedAt == 0 ||
            LastInCombatAt <= PullStartedAt ||
            ServiceContext.EncounterService.CurrentEncounter is not { } currentEncounter)
        {
            Forget();
            return;
        }

        var pull = new LongestPull((currentEncounter.Wipes ?? 0) + 1, LastInCombatAt - PullStartedAt, BossNameId, was_cleared ? 0 : BossHpTenths);
        Plugin.PluginLog.Information($"[Pulls] Pull {pull.Number} {(was_cleared ? "cleared" : "wiped")} after {TimeSpan.FromMilliseconds(pull.Milliseconds):m\\:ss} on boss {pull.BossNameId} at {pull.HpTenths / 10f:0.0}%.");
        RepositoryContext.EncounterRepository.KeepLongestPull(currentEncounter.Id, pull);
        Forget();
    }

    private static bool IsHighEndDuty()
    {
        return Sheets.TerritoryLookup.TryGetValue((uint)Plugin.ClientStateHandler.TerritoryType, out var currentTerritory) &&
               currentTerritory.LocationType == LocationType.HighEndContent;
    }

    private static void Forget()
    {
        PullStartedAt = 0;
        LastInCombatAt = 0;
        BossNameId = 0;
        BossHpTenths = 0;
    }

    #endregion
}
