using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntTrainReader
{
    #region Fields

    private const uint TownIntendedUse = 0;

    #endregion

    #region Properties

    private static uint LastTerritoryId { get; set; }
    private static bool IsCityTerritory { get; set; }

    #endregion

    #region Get

    public static HuntFrame? Read(uint your_job_id)
    {
        if (ServiceContext.ConfigService.GetConfig().TrackHunts == HuntTracking.None)
        {
            return null;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var currentTerritory = Sheets.TerritoryLookup.GetValueOrDefault(territoryId);
        var isOverworld = currentTerritory?.LocationType == LocationType.Overworld;
        var isDuty = currentTerritory?.LocationType.IsDuty() ?? false;
        var marks = isOverworld ? ReadMarks() : [];
        return new HuntFrame(territoryId, Plugin.PlayerState.CurrentWorld.RowId, isOverworld, isDuty, IsCity(territoryId), your_job_id, marks, TeleportWatcher.Read());
    }

    private static List<VisibleMark> ReadMarks()
    {
        return Plugin.ObjectTable.OfType<IBattleNpc>()
                                 .Select(n => (Npc: n, Info: HuntMarks.Of(n.BaseId)))
                                 .Where(m => m.Info != null)
                                 .Select(m => new VisibleMark(m.Npc.GameObjectId, m.Info!.Value, m.Npc.CurrentHp, m.Npc.MaxHp, m.Npc.Position))
                                 .ToList();
    }

    private static bool IsCity(uint territory_id)
    {
        if (territory_id != LastTerritoryId)
        {
            LastTerritoryId = territory_id;
            IsCityTerritory = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.TerritoryIntendedUse.RowId == TownIntendedUse;
        }

        return IsCityTerritory;
    }

    #endregion
}

public readonly record struct VisibleMark(ulong ObjectId, HuntMarkInfo Info, uint Hp, uint MaxHp, Vector3 Position)
{
    #region Properties

    public bool IsEngaged => this.Hp < this.MaxHp;

    public bool IsDead => this.Hp == 0;

    #endregion
}

public sealed record HuntFrame(uint TerritoryId, uint WorldId, bool IsOverworld, bool IsDuty, bool IsCity, uint YourJobId, List<VisibleMark> Marks, TeleportLanding? Landing);
