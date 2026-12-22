using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public readonly record struct VisibleMark(ulong ObjectId, HuntMarkInfo Info, uint Hp, uint MaxHp, Vector3 Position)
{
    #region Properties

    public bool IsEngaged => this.Hp < this.MaxHp;

    public bool IsDead => this.Hp == 0;

    #endregion
}

public sealed record HuntFrame(uint TerritoryId, uint WorldId, bool IsOverworld, bool IsDuty, bool IsCity, uint YourJobId, List<VisibleMark> Marks, TeleportLanding? Landing);

public static class HuntTrainReader
{
    #region Fields

    private const uint TownIntendedUse = 0;
    private static uint LastTerritoryId;
    private static bool IsCityTerritory;

    #endregion

    #region Methods

    public static HuntFrame? Read(uint your_job_id)
    {
        if (ServiceContext.ConfigService.GetConfig().TrackHunts == HuntTracking.None)
        {
            return null;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var currentTerritory = Sheets.TerritoryLookup.GetValueOrDefault(territoryId);
        var isOverworld = currentTerritory?.LocationType == LocationType.Overworld;
        return new HuntFrame(
            territoryId,
            Plugin.PlayerState.CurrentWorld.RowId,
            isOverworld,
            currentTerritory?.LocationType.IsDuty() ?? false,
            IsCity(territoryId),
            your_job_id,
            isOverworld ? ReadMarks() : [],
            TeleportWatcher.Read());
    }

    private static List<VisibleMark> ReadMarks()
    {
        return Plugin.ObjectCollection.OfType<IBattleNpc>()
                                      .Select(n => HuntMarks.Of(n.BaseId) is { } info ? new VisibleMark(n.GameObjectId, info, n.CurrentHp, n.MaxHp, n.Position) : (VisibleMark?)null)
                                      .OfType<VisibleMark>()
                                      .ToList();
    }

    private static bool IsCity(uint territory_id)
    {
        if (territory_id == LastTerritoryId)
        {
            return IsCityTerritory;
        }

        LastTerritoryId = territory_id;
        IsCityTerritory = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.TerritoryIntendedUse.RowId == TownIntendedUse;
        return IsCityTerritory;
    }

    #endregion
}
